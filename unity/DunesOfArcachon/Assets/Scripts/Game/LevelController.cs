using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Dunes.Language;
using UnityEngine;

namespace Dunes.Game
{
    /// <summary>Runs the level: who to talk to next, the conversations, and the review at the end.</summary>
    public class LevelController : MonoBehaviour
    {
        enum Stage { Intro, Walking, Talking, Closing, Scene, Summary, Practice, Finished }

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
        public BigWheel wheel;
        public Transform plane;
        public GameObject lantern, cityLights;
        public Vector3 beachArrival, wheelExit, airportArrival;

        [System.Serializable]
        public class Route { public Vector3[] points; }

        /// <summary>For each person, the places to pass on the way to them.</summary>
        public Route[] routes;
        int passed; // How many places on the current route are behind the player.

        public bool HasLantern { get { return lantern.activeSelf; } }

        int money;
        float dark;
        string caption = "";
        Texture2D black;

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
            lantern.SetActive(false);
            cityLights.SetActive(false); // Until the player looks out for it from the wheel.
            black = Fill(Color.black);
            ShowMarkers();
        }

        void Update()
        {
            // At full strength the lantern turns a close face orange, so it dims near people.
            float nearest = people.Min(p => Vector3.Distance(player.transform.position, p.transform.position));
            lantern.GetComponent<Light>().intensity = Mathf.Lerp(0.25f, 1.5f, (nearest - 4f) / 5f);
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

        /// <summary>Where to go now: the next place on the route, or the person at the end of it.</summary>
        public Vector3 NextPlace()
        {
            var points = routes[person].points;
            var goal = people[person].transform.position;
            while (passed < points.Length
                && (Flat(player.transform.position, points[passed]) < 2.5f || Flat(player.transform.position, goal) < Flat(points[passed], goal)))
                passed++;
            return passed < points.Length ? points[passed] : goal;
        }

        static float Flat(Vector3 a, Vector3 b) { return new Vector2(a.x - b.x, a.z - b.z).magnitude; }

        string Direction()
        {
            var way = NextPlace() - player.transform.position;
            way.y = 0f;
            float angle = Vector3.SignedAngle(player.transform.forward, way, Vector3.up);
            return Mathf.Abs(angle) < 30f ? "straight ahead" : Mathf.Abs(angle) > 140f ? "behind you" : angle < 0f ? "to your left" : "to your right";
        }

        void ShowMarkers()
        {
            bool over = stage == Stage.Summary;
            for (int i = 0; i < people.Length; i++)
                people[i].marker.SetActive(i == person && !over);
        }

        // ---------- For Autoplay ----------

        public bool CanWalk { get { return stage == Stage.Walking; } }
        public bool NextIsInReach { get { return Distance() < TalkDistance; } }

        public void StandNear(int index)
        {
            var who = people[index].transform;
            player.MoveTo(who.position + who.forward * 2.6f + Vector3.up * 0.2f);
        }

        public void Type(string words)
        {
            typed = words;
            Say();
        }

        public void TypeModelAnswer() { Type(Current.Turns[turn].Model); }

        // ---------- Talking ----------

        public void StartWalking()
        {
            stage = Stage.Walking;
            player.Frozen = false;
        }

        void PlayAgain()
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene(0);
        }

        void ShowHint()
        {
            hintsShown++;
            records[person].Hints++;
        }

        public void StartTalking()
        {
            stage = Stage.Talking;
            player.Frozen = true;
            player.Face(people[person].head.position);
            people[person].LookAt(player.transform.position);
            lens.subject = people[person].head;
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

        public void LeaveConversation()
        {
            feedback = "";
            lens.subject = null;
            money += Current.Money;
            var then = Current.Then;
            if (person + 1 < script.Length) person++;
            passed = 0;
            switch (then)
            {
                case StoryEvent.GetLantern: lantern.SetActive(true); break;
                case StoryEvent.TunnelToBeach: StartCoroutine(Travel("You go down the cellar steps and under the dune...", beachArrival, 334f)); return;
                case StoryEvent.CartToAirport: StartCoroutine(Travel("The cart rolls through the forest and down to the shore...", airportArrival, 200f)); return;
                case StoryEvent.RideWheel: StartCoroutine(Ride()); return;
                case StoryEvent.TakeOff: StartCoroutine(Fly()); return;
            }
            ShowMarkers();
            StartWalking();
        }

        // ---------- Scenes ----------

        IEnumerator Fade(float to)
        {
            while (!Mathf.Approximately(dark, to))
            {
                dark = Mathf.MoveTowards(dark, to, Time.deltaTime * 1.4f);
                yield return null;
            }
        }

        IEnumerator Travel(string words, Vector3 place, float heading)
        {
            stage = Stage.Scene;
            caption = words;
            yield return Fade(1f);
            player.MoveTo(place);
            player.Turn(heading, 0f);
            yield return new WaitForSeconds(1.8f);
            caption = "";
            ShowMarkers();
            StartWalking();
            yield return Fade(0f);
        }

        IEnumerator Ride()
        {
            stage = Stage.Scene;
            yield return Fade(1f);
            float usual = wheel.degreesPerSecond;
            wheel.degreesPerSecond = 11f;
            var cabin = wheel.LowestCabin();
            player.Seated = true;
            player.Frozen = false;
            player.Turn(90f, 8f); // East, over the dune.
            float turned = 0f;
            while (turned < 360f)
            {
                dark = Mathf.MoveTowards(dark, 0f, Time.deltaTime);
                turned += wheel.degreesPerSecond * Time.deltaTime;
                // Leaning out on the landward side, clear of the rim.
                player.MoveTo(cabin.position + new Vector3(1.9f, -2.1f, 0f));
                if (turned > 150f && !cityLights.activeSelf) cityLights.SetActive(true);
                caption = turned < 120f ? "Look east, over the dune and the forest..."
                    : turned > 150f && turned < 300f ? "There it is! The hidden city." : "";
                yield return null;
            }
            yield return Fade(1f);
            wheel.degreesPerSecond = usual;
            player.Seated = false;
            player.MoveTo(wheelExit);
            player.Turn(126f, -4f); // Towards the lanterns that lead up to the crest.
            caption = "Follow the lanterns back over the dune. The city is beyond the forest.";
            ShowMarkers();
            StartWalking();
            yield return Fade(0f);
            yield return new WaitForSeconds(7f);
            if (stage == Stage.Walking) caption = "";
        }

        IEnumerator Fly()
        {
            stage = Stage.Scene;
            yield return Fade(1f);
            player.Seated = true;
            var runway = new Vector3(-106f, plane.position.y, -72f);
            for (float t = 0f; t < 17f; t += Time.deltaTime)
            {
                dark = t < 14.5f ? Mathf.MoveTowards(dark, 0f, Time.deltaTime) : Mathf.MoveTowards(dark, 1f, Time.deltaTime * 0.5f);
                float rolled = 2f * t + 2.1f * t * t, air = Mathf.Max(0f, rolled - 190f);
                float height = 0.19f * air * Mathf.Clamp01(air / 90f);
                plane.position = runway + new Vector3(0f, height, -rolled);
                plane.rotation = Quaternion.Euler(-11f * Mathf.Clamp01(air / 60f), 180f, 0f);
                player.MoveTo(plane.position + new Vector3(3f, 1.2f, 13f));
                player.Turn(188f, 5f - 9f * Mathf.Clamp01(air / 120f));
                yield return null;
            }
            yield return Fade(1f);
            caption = "";
            stage = Stage.Summary;
            practice = Enumerable.Range(0, script.Length).Where(i => records[i].NeedsPractice).ToList();
            ShowMarkers();
            player.Frozen = true;
            yield return Fade(0.75f);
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

            if (dark > 0f)
            {
                GUI.color = new Color(1f, 1f, 1f, dark);
                GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), black);
                GUI.color = Color.white;
            }
            if (caption != "")
            {
                var words = new GUIStyle(body) { alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } };
                GUI.Label(new Rect(0f, 590f * unit, Screen.width, 60f * unit), caption, words);
            }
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
            GUILayout.Label("Take off", title);
            GUILayout.Label("Night on the Dunes of Arcachon. You want to get on a plane and fly away, but first you need a ticket, and you have no money. Ten people can help you, if you find the right phrasal verbs.", body);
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
                : "Next: " + Current.Name + ", " + Current.Role + ", " + Mathf.RoundToInt(metres) + " m, " + Direction();
            var box = new Rect((width / 2f - 300f) * unit, 24f * unit, 600f * unit, 46f * unit);
            GUI.Box(box, GUIContent.none, panel);
            var centred = new GUIStyle(body) { alignment = TextAnchor.MiddleCenter };
            GUI.Label(box, text, centred);
            if (money == 0) return;
            var purse = new Rect((width - 190f) * unit, 24f * unit, 166f * unit, 46f * unit);
            GUI.Box(purse, GUIContent.none, panel);
            GUI.Label(purse, "\u20AC" + money + " of \u20AC" + DunesLevel.TicketPrice, centred);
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
            Begin(width, 860f, 660f, 0.5f);
            GUILayout.Label("You took off!", title);
            for (int i = 0; i < script.Length; i++)
            {
                string how = records[i].NeedsPractice ? "worth another look"
                    : records[i].Mistakes + records[i].Hints == 0 ? "first time, no help" : "got there with a little help";
                GUILayout.Label(script[i].Verb.Name + ": " + script[i].Verb.Meaning + "  (" + how + ")", small);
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
            GUILayout.Label("You found your way from the dunes to the sky, one phrasal verb at a time.", body);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Play again", button)) clicked = PlayAgain;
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
            small = Text(17, new Color(0.24f, 0.25f, 0.31f), FontStyle.Normal);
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
