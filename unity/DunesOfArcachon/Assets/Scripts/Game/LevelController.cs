using System.Collections.Generic;
using System.Linq;
using Dunes.Language;
using UnityEngine;

namespace Dunes.Game
{
    /// <summary>Runs the level: who to talk to next, the conversations, and the review at the end.</summary>
    public class LevelController : MonoBehaviour
    {
        enum Stage { Intro, Walking, Talking, Closing, Summary, Practice, Finished }

        class Record
        {
            public int Mistakes, Hints;
            public readonly List<string> Said = new List<string>();
            public bool NeedsPractice { get { return Mistakes >= 2 || Hints >= 2; } }
        }

        const float TalkDistance = 4.5f;
        const string InputName = "answer";

        public PlayerWalker player;
        public Townsperson[] people;
        public NightLens lens;

        readonly Interaction[] script = DunesLevel.Interactions;
        Record[] records;
        List<int> practice = new List<int>();
        Stage stage = Stage.Intro;
        int person, turn, hintsShown, practiceAt, practiceTries;
        string typed = "", feedback = "";
        bool practiceDone;
        // Clicks run in Update: changing what is drawn halfway through OnGUI breaks its layout.
        System.Action clicked;
        float unit, styledFor; // Screen pixels per layout unit; the window is always 720 units high.
        GUIStyle title, body, small, good, field, button, panel;

        Interaction Current { get { return script[person]; } }

        void Start()
        {
            records = script.Select(_ => new Record()).ToArray();
            player.Frozen = true;
            ShowMarkers();
        }

        void Update()
        {
            if (clicked != null)
            {
                var action = clicked;
                clicked = null;
                action();
                return;
            }
            // Key up, not key down, so that the "e" is not typed into the answer box.
            if (stage == Stage.Walking && Distance() < TalkDistance && Input.GetKeyUp(KeyCode.E)) StartTalking();
        }

        float Distance() { return Vector3.Distance(player.transform.position, people[person].transform.position); }

        void ShowMarkers()
        {
            for (int i = 0; i < people.Length; i++)
                people[i].marker.SetActive(i == person && stage != Stage.Summary);
        }

        void StartWalking()
        {
            stage = Stage.Walking;
            player.Frozen = false;
        }

        void StopLevel()
        {
            enabled = false; // Stops OnGUI and Update; the player can walk freely.
            player.Frozen = false;
        }

        void ShowHint()
        {
            hintsShown++;
            records[person].Hints++;
        }

        void StartTalking()
        {
            stage = Stage.Talking;
            player.Frozen = true;
            player.Face(people[person].transform.position);
            people[person].LookAt(player.transform.position);
            lens.subject = people[person].transform;
            BeginTurn(0);
        }

        void BeginTurn(int index)
        {
            turn = index;
            hintsShown = 0;
            typed = "";
            feedback = "";
        }

        void Say()
        {
            var result = AnswerChecker.Check(typed, Current.Turns[turn], Current.Verb);
            if (!result.Ok)
            {
                if (result.Verdict != Verdict.Empty) records[person].Mistakes++;
                feedback = result.Message;
                return;
            }
            records[person].Said.Add(typed.Trim());
            string note = result.Message;
            if (turn + 1 < Current.Turns.Length) BeginTurn(turn + 1);
            else stage = Stage.Closing;
            feedback = note;
        }

        void LeaveConversation()
        {
            feedback = "";
            lens.subject = null;
            if (person + 1 < script.Length)
            {
                person++;
                StartWalking();
            }
            else
            {
                stage = Stage.Summary;
                practice = Enumerable.Range(0, script.Length).Where(i => records[i].NeedsPractice).ToList();
            }
            ShowMarkers();
        }

        void BeginPractice(int index)
        {
            practiceAt = index;
            practiceTries = 0;
            practiceDone = false;
            typed = "";
            feedback = "";
            stage = index < practice.Count ? Stage.Practice : Stage.Finished;
        }

        void CheckPractice()
        {
            var source = script[practice[practiceAt]];
            practiceDone = AnswerChecker.CheckTransformation(typed, source.Review);
            if (!practiceDone) practiceTries++;
            feedback = practiceDone ? "Correct. " + source.Verb.Rule
                : practiceTries < 2 ? "Not yet. Type only the missing words, and think about \"" + source.Verb.Meaning + "\"."
                : "The answer is \"" + source.Review.Answers[0] + "\". Type it to continue.";
        }

        // ---------- Drawing ----------

        void OnGUI()
        {
            // Sizes are scaled one by one, because scaling GUI.matrix would blur the text.
            unit = Screen.height / 720f;
            if (panel == null || styledFor != unit) MakeStyles();
            float width = Screen.width / unit;

            switch (stage)
            {
                case Stage.Intro: DrawIntro(width); break;
                case Stage.Walking: DrawWalking(width); break;
                case Stage.Talking: DrawTalking(width); break;
                case Stage.Closing: DrawClosing(width); break;
                case Stage.Summary: DrawSummary(width); break;
                case Stage.Practice: DrawPractice(width); break;
                case Stage.Finished: DrawFinished(width); break;
            }
        }

        void DrawIntro(float width)
        {
            Begin(width, 620f, 330f, 0.5f);
            GUILayout.Label("The Dunes of Arcachon", title);
            GUILayout.Label("It's nine in the evening. Leave the old town, cross the dune and go down to the lights on the shore. Five people on the way will talk to you, and each conversation practises one phrasal verb.", body);
            GUILayout.Label("Walk with WASD or the arrow keys, look with the mouse, and hold Shift to run. Follow the yellow markers.", small);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Start walking", button)) clicked = StartWalking;
            End();
        }

        void DrawWalking(float width)
        {
            float metres = Distance();
            string text = metres < TalkDistance
                ? "Press E to talk to " + Current.Name
                : "Next: " + Current.Name + ", " + Current.Role + "  (" + Mathf.RoundToInt(metres) + " m)";
            var box = new Rect((width / 2f - 220f) * unit, 24f * unit, 440f * unit, 46f * unit);
            GUI.Box(box, GUIContent.none, panel);
            var centred = new GUIStyle(body) { alignment = TextAnchor.MiddleCenter };
            GUI.Label(box, text, centred);
        }

        void DrawTalking(float width)
        {
            var line = Current.Turns[turn];
            Begin(width, 760f, 350f, 1f);
            GUILayout.Label(Current.Name + ", " + Current.Role, title);
            GUILayout.Label(line.NpcLine, body);
            GUILayout.Space(8f * unit);
            GUILayout.Label("Your goal: " + line.Goal, good);
            if (InputRow("Say it")) clicked = Say;
            if (feedback != "") GUILayout.Label(feedback, body);
            if (hintsShown > 0) GUILayout.Label(HintText(line), small);
            GUILayout.FlexibleSpace();
            if (hintsShown < 3 && GUILayout.Button(hintsShown == 0 ? "Give me a hint" : hintsShown == 1 ? "Another hint" : "Show me the answer", button, GUILayout.Width(220f * unit)))
                clicked = ShowHint;
            End();
        }

        string HintText(Turn line)
        {
            switch (hintsShown)
            {
                case 1: return "The phrasal verb means \"" + Current.Verb.Meaning + "\".";
                case 2: return line.Gapped;
                default: return "You could say: " + line.Model + "  Now type it yourself.";
            }
        }

        void DrawClosing(float width)
        {
            Begin(width, 760f, 350f, 1f);
            GUILayout.Label(Current.Name + ", " + Current.Role, title);
            GUILayout.Label(Current.Closing, body);
            GUILayout.Space(10f * unit);
            GUILayout.Label("You used: " + Current.Verb.Name + " (" + Current.Verb.Meaning + ")", good);
            foreach (var said in records[person].Said) GUILayout.Label("\u201C" + said + "\u201D", small);
            GUILayout.Label(feedback != "" ? feedback : Current.Verb.Rule, body);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Continue", button, GUILayout.Width(220f * unit))) clicked = LeaveConversation;
            End();
        }

        void DrawSummary(float width)
        {
            Begin(width, 760f, 480f, 0.5f);
            GUILayout.Label("You crossed the dune", title);
            for (int i = 0; i < script.Length; i++)
            {
                string how = records[i].NeedsPractice ? "worth another look"
                    : records[i].Mistakes + records[i].Hints == 0 ? "first time, no help" : "got there with a little help";
                GUILayout.Label(script[i].Verb.Name + ": " + script[i].Verb.Meaning + "  (" + how + ")", body);
            }
            GUILayout.FlexibleSpace();
            string label = practice.Count == 0 ? "Finish" : "Practise " + practice.Count + (practice.Count == 1 ? " verb again" : " verbs again");
            if (GUILayout.Button(label, button)) clicked = () => BeginPractice(0);
            End();
        }

        void DrawPractice(float width)
        {
            var source = script[practice[practiceAt]];
            var item = source.Review;
            Begin(width, 760f, 420f, 0.5f);
            GUILayout.Label("Sentence transformation", title);
            GUILayout.Label("Complete the second sentence so that it means the same. Use the word in capitals, and don't change it.", small);
            GUILayout.Space(8f * unit);
            GUILayout.Label(item.Original, body);
            GUILayout.Label(item.KeyWord, good);
            GUILayout.Label(item.Before + " __________ " + item.After, body);
            if (!practiceDone && InputRow("Check")) clicked = CheckPractice;
            if (feedback != "") GUILayout.Label(feedback, body);
            GUILayout.FlexibleSpace();
            if (practiceDone && GUILayout.Button("Continue", button, GUILayout.Width(220f * unit))) clicked = () => BeginPractice(practiceAt + 1);
            End();
        }

        void DrawFinished(float width)
        {
            Begin(width, 620f, 240f, 0.5f);
            GUILayout.Label("Level complete", title);
            GUILayout.Label("You can pick up, try on, sign up, fill in and look for. Enjoy the view.", body);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Keep exploring", button)) clicked = StopLevel;
            End();
        }

        /// <summary>The answer box and its button. Returns true when the learner submits.</summary>
        bool InputRow(string label)
        {
            var e = Event.current;
            bool enter = e.type == EventType.KeyDown && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter);
            if (enter) e.Use();
            GUILayout.BeginHorizontal();
            GUI.SetNextControlName(InputName);
            typed = GUILayout.TextField(typed, 160, field, GUILayout.Height(40f * unit));
            bool pressed = GUILayout.Button(label, button, GUILayout.Width(110f * unit));
            GUILayout.EndHorizontal();
            if (GUI.GetNameOfFocusedControl() != InputName) GUI.FocusControl(InputName);
            return enter || pressed;
        }

        void Begin(float width, float w, float h, float vertical)
        {
            w = Mathf.Min(w, width - 40f);
            GUILayout.BeginArea(new Rect((width - w) / 2f * unit, ((720f - h - 40f) * vertical + 20f) * unit, w * unit, h * unit), panel);
        }

        void End() { GUILayout.EndArea(); }

        void MakeStyles()
        {
            styledFor = unit;
            var ink = new Color(0.16f, 0.17f, 0.22f);
            panel = new GUIStyle { padding = Inset(28, 22), normal = { background = Fill(new Color(0.99f, 0.97f, 0.92f, 0.96f)) } };
            title = Text(26, ink, FontStyle.Bold);
            body = Text(19, ink, FontStyle.Normal);
            small = Text(16, new Color(0.35f, 0.36f, 0.42f), FontStyle.Normal);
            good = Text(19, new Color(0.02f, 0.38f, 0.42f), FontStyle.Bold);
            field = Text(19, ink, FontStyle.Normal);
            field.wordWrap = false;
            field.clipping = TextClipping.Clip;
            field.padding = Inset(12, 8);
            field.normal.background = field.focused.background = field.hover.background = Fill(Color.white);
            field.focused.textColor = field.hover.textColor = ink;
            button = Text(18, Color.white, FontStyle.Bold);
            button.alignment = TextAnchor.MiddleCenter;
            button.padding = Inset(16, 9);
            button.normal.background = Fill(new Color(0.02f, 0.42f, 0.47f));
            button.hover.background = button.active.background = Fill(new Color(0.01f, 0.32f, 0.36f));
            button.hover.textColor = button.active.textColor = Color.white;
        }

        RectOffset Inset(int sides, int ends)
        {
            int x = Mathf.RoundToInt(sides * unit), y = Mathf.RoundToInt(ends * unit);
            return new RectOffset(x, x, y, y);
        }

        GUIStyle Text(int size, Color colour, FontStyle style)
        {
            return new GUIStyle
            {
                fontSize = Mathf.RoundToInt(size * unit), fontStyle = style, wordWrap = true,
                margin = Inset(0, 5), normal = { textColor = colour }
            };
        }

        static Texture2D Fill(Color colour)
        {
            var texture = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave };
            texture.SetPixel(0, 0, colour);
            texture.Apply();
            return texture;
        }
    }
}
