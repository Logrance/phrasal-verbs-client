using System.Collections.Generic;

namespace Dunes.Language
{
    /// <summary>A phrasal verb and what the checker needs to know about it.</summary>
    public sealed class PhrasalVerb
    {
        public string Base, Past, Ing, Third, Particle, Meaning, Rule;

        /// <summary>True for "pick it up"; false for "look for it".</summary>
        public bool Separable;

        /// <summary>Preposition needed before a noun, as in "sign up FOR a class".</summary>
        public string Preposition;

        /// <summary>Another correct particle, as in "fill out a form". Accepted with a note.</summary>
        public string AlsoParticle, AlsoNote;

        /// <summary>What the verb means with other particles, for wrong-particle feedback.</summary>
        public Dictionary<string, string> Confusions = new Dictionary<string, string>();

        /// <summary>One-word verbs a learner may use instead.</summary>
        public string[] Synonyms = new string[0];

        public string Name { get { return Base + " " + Particle; } }

        public bool IsForm(string word)
        {
            return word == Base || word == Past || word == Ing || word == Third;
        }
    }

    /// <summary>One thing the learner has to say.</summary>
    public sealed class Turn
    {
        public string NpcLine, Goal, Gapped, Model;

        /// <summary>Nouns that count as the object. Empty when no object is needed.</summary>
        public string[] Objects = new string[0];

        /// <summary>The pronoun this turn practises ("it" or "them"), or null.</summary>
        public string Pronoun;
    }

    /// <summary>A key word transformation, used in the review for verbs that needed help.</summary>
    public sealed class Transformation
    {
        public string Original, KeyWord, Before, After;
        public string[] Answers;
    }

    public sealed class Interaction
    {
        public string Name, Role, Closing;
        public PhrasalVerb Verb;
        public Turn[] Turns;
        public Transformation Review;
    }

    public static class DunesLevel
    {
        public static readonly Interaction[] Interactions =
        {
            new Interaction
            {
                Name = "Hugo", Role = "food stall",
                Verb = new PhrasalVerb
                {
                    Base = "pick", Past = "picked", Ing = "picking", Third = "picks", Particle = "up",
                    Separable = true, Meaning = "collect something that is ready for you",
                    Rule = "You can say \"pick up the sandwiches\" or \"pick the sandwiches up\". With a pronoun, only \"pick them up\" is correct.",
                    Confusions = { { "out", "\"Pick out\" means to choose something from a group." } },
                    Synonyms = new[] { "collect", "get", "take" }
                },
                Turns = new[]
                {
                    new Turn
                    {
                        NpcLine = "Good evening! What can I do for you?",
                        Goal = "Say you are here to collect the sandwiches you ordered.",
                        Gapped = "I'm here to p___ u_ my sandwiches.",
                        Model = "I'm here to pick up my sandwiches.",
                        Objects = new[] { "sandwich", "sandwiches", "order", "food", "lunch" }
                    },
                    new Turn
                    {
                        NpcLine = "Ah yes, two cheese sandwiches. Sorry, they need five more minutes.",
                        Goal = "Say you will collect them in five minutes. Use \"them\".",
                        Gapped = "No problem. I'll p___ them u_ in five minutes.",
                        Model = "No problem. I'll pick them up in five minutes.",
                        Pronoun = "them"
                    }
                },
                Closing = "Great... and here they are already! The town gate is down the street. Just follow the lamps.",
                Review = new Transformation
                {
                    Original = "I'll collect the tickets after lunch.", KeyWord = "UP",
                    Before = "I'll", After = "after lunch.",
                    Answers = new[] { "pick up the tickets", "pick the tickets up" }
                }
            },
            new Interaction
            {
                Name = "Ines", Role = "jacket stall",
                Verb = new PhrasalVerb
                {
                    Base = "try", Past = "tried", Ing = "trying", Third = "tries", Particle = "on",
                    Separable = true, Meaning = "put on clothes or shoes to see if they fit",
                    Rule = "You can say \"try on the jacket\" or \"try the jacket on\". With a pronoun, only \"try it on\" is correct.",
                    Confusions = { { "out", "\"Try out\" means to test how well something works." } },
                    Synonyms = new[] { "test", "wear", "put" }
                },
                Turns = new[]
                {
                    new Turn
                    {
                        NpcLine = "Are you going to the dune? It's cold up there at night. This jacket is only ten euros.",
                        Goal = "Ask if you can test the jacket for size first.",
                        Gapped = "Can I t__ o_ the jacket first?",
                        Model = "Can I try on the jacket first?",
                        Objects = new[] { "jacket", "coat", "one", "this", "that" }
                    },
                    new Turn
                    {
                        NpcLine = "Of course. Hmm, that one looks a bit small. Here is a bigger one.",
                        Goal = "Thank Ines and say you will test the bigger one. Use \"it\".",
                        Gapped = "Thanks. I'll t__ it o_.",
                        Model = "Thanks. I'll try it on.",
                        Pronoun = "it"
                    }
                },
                Closing = "It looks good on you! Go through the gate and the pine trees, then climb the wooden steps.",
                Review = new Transformation
                {
                    Original = "Can I see if these shoes fit me?", KeyWord = "TRY",
                    Before = "Can I", After = "?",
                    Answers = new[] { "try on these shoes", "try these shoes on" }
                }
            },
            new Interaction
            {
                Name = "Malik", Role = "night flight guide",
                Verb = new PhrasalVerb
                {
                    Base = "sign", Past = "signed", Ing = "signing", Third = "signs", Particle = "up",
                    Separable = false, Preposition = "for", Meaning = "put your name on the list for an activity",
                    Rule = "Say \"sign up for\" before the activity: \"sign up for a flight\". With no activity, stop at \"up\": \"Can I sign up?\"",
                    Confusions =
                    {
                        { "in", "\"Sign in\" means to write your name when you arrive, or to log in." },
                        { "on", "\"Sign on\" usually means to start a job or log on." }
                    },
                    Synonyms = new[] { "register", "join", "book", "enrol" }
                },
                Turns = new[]
                {
                    new Turn
                    {
                        NpcLine = "You made it to the top! See the airfield lights down there? We have a night flight over the bay at ten o'clock.",
                        Goal = "Say you would like to put your name down for the flight.",
                        Gapped = "I'd like to s___ u_ f__ the flight.",
                        Model = "I'd like to sign up for the flight.",
                        Objects = new[] { "flight", "tour", "trip", "plane", "it", "one", "that" }
                    },
                    new Turn
                    {
                        NpcLine = "Great, you're on the list. There is one more place, if you know anyone.",
                        Goal = "Ask if your friend can join the list too.",
                        Gapped = "Can my friend s___ u_ too?",
                        Model = "Can my friend sign up too?"
                    }
                },
                Closing = "Of course! Now go down to the airfield and find Camille, next to the red and white hut.",
                Review = new Transformation
                {
                    Original = "Anna put her name on the list for the surf course.", KeyWord = "SIGNED",
                    Before = "Anna", After = "the surf course.",
                    Answers = new[] { "signed up for" }
                }
            },
            new Interaction
            {
                Name = "Camille", Role = "airfield desk",
                Verb = new PhrasalVerb
                {
                    Base = "fill", Past = "filled", Ing = "filling", Third = "fills", Particle = "in",
                    Separable = true, Meaning = "write the information a form asks for",
                    Rule = "You can say \"fill in the form\" or \"fill the form in\". With a pronoun, only \"fill it in\" is correct.",
                    AlsoParticle = "out",
                    AlsoNote = "\"Fill out\" is also correct, and very common in American English. \"Fill in\" is more usual in Britain.",
                    Confusions = { { "up", "\"Fill up\" means to make something full, like a petrol tank." } },
                    Synonyms = new[] { "complete", "write" }
                },
                Turns = new[]
                {
                    new Turn
                    {
                        NpcLine = "Good evening! Are you here for the night flight? I need a form with your name and phone number, please.",
                        Goal = "Ask if you need to complete the form now.",
                        Gapped = "Do I need to f___ i_ the form now?",
                        Model = "Do I need to fill in the form now?",
                        Objects = new[] { "form", "paper" }
                    },
                    new Turn
                    {
                        NpcLine = "Yes, please. It only takes a minute. Do you need a pen?",
                        Goal = "Say you have a pen and you will complete it now. Use \"it\".",
                        Gapped = "I have a pen. I'll f___ it i_ now.",
                        Model = "I have a pen. I'll fill it in now.",
                        Pronoun = "it"
                    }
                },
                Closing = "Perfect, thank you. You have an hour before the flight. Go and see the big wheel, along the beach!",
                Review = new Transformation
                {
                    Original = "You must complete this form before you park.", KeyWord = "IN",
                    Before = "You must", After = "before you park.",
                    Answers = new[] { "fill in this form", "fill this form in" }
                }
            },
            new Interaction
            {
                Name = "Lea", Role = "big wheel",
                Verb = new PhrasalVerb
                {
                    Base = "look", Past = "looked", Ing = "looking", Third = "looks", Particle = "for",
                    Separable = false, Meaning = "try to find something",
                    Rule = "\"Look for\" never separates. The object always comes after \"for\": \"look for my bag\", \"look for it\".",
                    Confusions =
                    {
                        { "at", "\"Look at\" means to point your eyes at something you can already see." },
                        { "after", "\"Look after\" means to take care of someone or something." },
                        { "up", "\"Look up\" means to find information, for example in a dictionary." }
                    },
                    Synonyms = new[] { "find", "search", "lost" }
                },
                Turns = new[]
                {
                    new Turn
                    {
                        NpcLine = "Hello! You look worried. Is everything all right?",
                        Goal = "Say you are trying to find your blue bag.",
                        Gapped = "I'm l______ f__ my blue bag.",
                        Model = "I'm looking for my blue bag.",
                        Objects = new[] { "bag", "backpack", "rucksack" }
                    },
                    new Turn
                    {
                        NpcLine = "Oh no! It's very dark tonight, and the beach is very big.",
                        Goal = "Ask Lea to help you find it. Use \"it\".",
                        Gapped = "Can you help me l___ f__ it?",
                        Model = "Can you help me look for it?",
                        Pronoun = "it"
                    }
                },
                Closing = "Of course. Wait... is that it, next to my ticket hut? You're lucky tonight!",
                Review = new Transformation
                {
                    Original = "Tom is trying to find his keys.", KeyWord = "LOOKING",
                    Before = "Tom", After = "his keys.",
                    Answers = new[] { "is looking for" }
                }
            }
        };
    }
}
