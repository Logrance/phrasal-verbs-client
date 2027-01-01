using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Dunes.Language
{
    public enum Verdict
    {
        Correct, Empty, NoVerb, UsedSynonym, MissingParticle, WrongParticle, PronounOrder,
        CannotSeparate, MissingObject, UsePronoun, MissingPreposition, NeedsBaseForm,
        MissingTo, NeedsIng, MissingBe, Negative
    }

    public struct CheckResult
    {
        public Verdict Verdict;
        public string Message;
        public bool Ok { get { return Verdict == Verdict.Correct; } }

        public CheckResult(Verdict verdict, string message)
        {
            Verdict = verdict;
            Message = message;
        }
    }

    /// <summary>
    /// Decides whether a typed line uses the target phrasal verb correctly. It checks the verb and
    /// the grammar right around it, not the whole sentence.
    /// </summary>
    public static class AnswerChecker
    {
        const string Break = "|";
        const int ParticleReach = 6;

        static readonly HashSet<string> Particles = Set("up on in out for at off down over away after into back forward");
        static readonly HashSet<string> ObjectPronouns = Set("it them him her me us you");
        static readonly HashSet<string> Modals = Set(
            "to can can't could couldn't will won't would should shall must may might i'll we'll you'll he'll she'll they'll " +
            "i'd we'd do don't did didn't does doesn't let's");
        static readonly HashSet<string> BeForms = Set("am is are was were i'm we're you're they're he's she's");
        static readonly HashSet<string> Wanting = Set("want wants need needs like");
        static readonly HashSet<string> Subjects = Set("i you we he she they");
        static readonly HashSet<string> Fillers = Set("just please also now quickly still really maybe probably only here");
        static readonly HashSet<string> BetweenModalAndVerb = Set(
            "i you we he she they my your our friend friends plane flight the just please also now quickly still really maybe probably only");
        static readonly HashSet<string> Determiners = Set("the a an this that my your one ten night flight");
        static readonly HashSet<string> BareVerbs = Set("fly go travel take leave see visit start meet get be ride have");

        public static CheckResult Check(string text, Turn turn, PhrasalVerb verb)
        {
            var t = Tokenise(text);
            if (t.All(x => x == Break))
                return Fail(Verdict.Empty, "Type what you want to say.");

            CheckResult? first = null;
            for (int i = 0; i < t.Count; i++)
            {
                if (!verb.IsForm(t[i])) continue;
                var result = CheckAt(t, i, turn, verb);
                if (result.Ok) return result;
                // "I'll try to..." is an ordinary use of the verb, so prefer a more specific failure.
                if (first == null || first.Value.Verdict == Verdict.MissingParticle) first = result;
            }
            if (first != null) return first.Value;

            var synonym = verb.Synonyms.FirstOrDefault(t.Contains);
            return synonym != null
                ? Fail(Verdict.UsedSynonym, "People would understand \"" + synonym + "\", but there is a phrasal verb for this. It means \"" + verb.Meaning + "\".")
                : Fail(Verdict.NoVerb, "You need a phrasal verb that means \"" + verb.Meaning + "\".");
        }

        public static bool CheckTransformation(string text, Transformation item)
        {
            Func<string, string> clean = s => string.Join(" ", Tokenise(s).Where(x => x != Break).ToArray());
            var answer = clean(text);
            return item.Answers.Any(a => clean(a) == answer);
        }

        static CheckResult CheckAt(List<string> t, int v, Turn turn, PhrasalVerb verb)
        {
            string note = "";
            int p = FindAfter(t, v, w => w == verb.Particle);
            if (p < 0 && verb.AlsoParticle != null)
            {
                p = FindAfter(t, v, w => w == verb.AlsoParticle);
                if (p >= 0) note = verb.AlsoNote;
            }
            if (p < 0)
            {
                int wrong = FindAfter(t, v, Particles.Contains);
                if (wrong < 0)
                    return Fail(Verdict.MissingParticle, "\"" + Capital(t[v]) + "\" needs a small word after it to make the phrasal verb.");
                string meaning;
                return Fail(Verdict.WrongParticle, verb.Confusions.TryGetValue(t[wrong], out meaning)
                    ? meaning + " You need a different small word."
                    : "\"" + Capital(t[v]) + "\" is right, but \"" + t[wrong] + "\" is the wrong small word here.");
            }

            var middle = t.GetRange(v + 1, p - v - 1);
            string next = p + 1 < t.Count ? t[p + 1] : Break;
            // What follows the whole verb, after "for" or "to" if it has one.
            int end = verb.Preposition != null && next == verb.Preposition ? p + 1 : p;
            string after = end + 1 < t.Count ? t[end + 1] : Break;
            bool pronounInside = middle.Count == 1 && ObjectPronouns.Contains(middle[0]);
            bool nounInside = middle.Any(turn.Objects.Contains);

            if (verb.Separable && middle.Count == 0 && (next == "it" || next == "them"))
                return Fail(Verdict.PronounOrder, "Nearly. \"" + Capital(next) + "\" has to go in the middle: " + t[v] + " + " + next + " + " + t[p] + ".");
            if (!verb.Separable && (pronounInside || nounInside))
                return Fail(Verdict.CannotSeparate, "Keep \"" + t[v] + " " + t[p] + "\" together. You can't put anything in the middle of this one.");

            var form = CheckForm(t, v, verb);
            if (form != null) return form.Value;

            if (verb.PrepositionAlways && end == p)
                return Fail(Verdict.MissingPreposition, "This phrasal verb has three parts. You need one more small word after \"" + t[v] + " " + t[p] + "\".");
            if (verb.Preposition != null && turn.Pronoun == null && Determiners.Contains(next))
                return Fail(Verdict.MissingPreposition, "You need one more small word: \"" + verb.Name + " ___ " + next + "...\"");
            if (verb.Preposition == "to" && BareVerbs.Contains(after))
                return Fail(Verdict.NeedsIng, "This \"to\" is part of the phrasal verb, so the next verb needs -ing, as in \"looking forward to flying\".");

            if (turn.Pronoun != null)
            {
                bool used = verb.Separable ? middle.Count == 1 && middle[0] == turn.Pronoun : after == turn.Pronoun;
                if (!used)
                    return Fail(Verdict.UsePronoun, "The phrasal verb is right. Now say it with \"" + turn.Pronoun + "\", because you both know what you're talking about.");
            }
            else if (turn.Objects.Length > 0)
            {
                bool hasObject = pronounInside || ObjectPronouns.Contains(after) || t.Any(turn.Objects.Contains);
                if (!hasObject)
                    return Fail(Verdict.MissingObject, "Good phrasal verb. Now say what you want to " + verb.Name + ".");
            }
            return new CheckResult(Verdict.Correct, note);
        }

        static CheckResult? CheckForm(List<string> t, int v, PhrasalVerb verb)
        {
            string word = t[v];

            int back = v - 1;
            while (back >= 0 && BetweenModalAndVerb.Contains(t[back])) back--;
            bool afterModal = back >= 0 && Modals.Contains(t[back]);
            if (afterModal && word != verb.Base)
                return Fail(Verdict.NeedsBaseForm, "After \"" + t[back] + "\", use the basic form: \"" + verb.Base + "\", not \"" + word + "\".");

            for (int i = v - 1; i >= Math.Max(0, v - 3) && t[i] != Break; i--)
                if (i > 0 && t[i - 1] != Break && (t[i] == "not" || t[i].EndsWith("n't")))
                    return Fail(Verdict.Negative, "The phrasal verb is there, but your sentence says the opposite. Read the goal again.");

            int prev = v - 1;
            while (prev >= 0 && Fillers.Contains(t[prev])) prev--;
            if (prev < 0) return null;
            string before = t[prev];
            string beforeThat = prev > 0 ? t[prev - 1] : "";

            if (word == verb.Base && Wanting.Contains(before))
                return Fail(Verdict.MissingTo, "You need \"to\" between \"" + before + "\" and \"" + word + "\".");
            bool asked = Subjects.Contains(before) && BeForms.Contains(beforeThat); // "Are you look..."
            if (word == verb.Base && (asked || BeForms.Contains(before)))
                return Fail(Verdict.NeedsIng, "After \"" + (asked ? beforeThat + " " : "") + before + "\", use the -ing form: \"" + verb.Ing + "\".");
            if (word == verb.Ing && Subjects.Contains(before) && !BeForms.Contains(beforeThat))
                return Fail(Verdict.MissingBe, "Before \"" + word + "\" you need a form of \"be\", as in \"I'm " + word + "\".");
            return null;
        }

        static int FindAfter(List<string> t, int v, Func<string, bool> match)
        {
            for (int i = v + 1; i < t.Count && i <= v + ParticleReach && t[i] != Break; i++)
                if (match(t[i])) return i;
            return -1;
        }

        /// <summary>Lower-case words, with a Break token where punctuation ends a clause.</summary>
        static List<string> Tokenise(string text)
        {
            var spaced = new StringBuilder();
            foreach (char raw in (text ?? "").ToLowerInvariant())
            {
                char c = raw == '\u2019' || raw == '\u2018' || raw == '`' ? '\'' : raw;
                if (char.IsLetterOrDigit(c) || c == '\'') spaced.Append(c);
                else if (".,!?;:\n".IndexOf(c) >= 0) spaced.Append(' ').Append(Break).Append(' ');
                else spaced.Append(' ');
            }
            return spaced.ToString().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).ToList();
        }

        static CheckResult Fail(Verdict verdict, string message) { return new CheckResult(verdict, message); }
        static HashSet<string> Set(string words) { return new HashSet<string>(words.Split(' ')); }
        static string Capital(string word) { return char.ToUpperInvariant(word[0]) + word.Substring(1); }
    }
}
