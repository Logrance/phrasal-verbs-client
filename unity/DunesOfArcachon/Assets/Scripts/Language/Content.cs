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

        /// <summary>True when the preposition is part of the verb, as in "look forward TO".</summary>
        public bool PrepositionAlways;

        /// <summary>Another correct particle, as in "fill out a form". Accepted with a note.</summary>
        public string AlsoParticle, AlsoNote;

        /// <summary>What the verb means with other particles, for wrong-particle feedback.</summary>
        public Dictionary<string, string> Confusions = new Dictionary<string, string>();

        /// <summary>One-word verbs a learner may use instead.</summary>
        public string[] Synonyms = new string[0];

        public string Name { get { return Base + " " + Particle + (PrepositionAlways ? " " + Preposition : ""); } }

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

    /// <summary>What happens in the world when a conversation ends.</summary>
    public enum StoryEvent { None, GetLantern, TunnelToBeach, RideWheel, CartToAirport, TakeOff }

    public sealed class Interaction
    {
        /// <summary>Euros the player earns, or pays when it is below zero.</summary>
        public int Money;
        public StoryEvent Then;

        public string Name, Role, Closing;
        public PhrasalVerb Verb;
        public Turn[] Turns;
        public Transformation Review;
    }

    /// <summary>
    /// The story, in order. The route is dunes, pine forest, secret tavern, big wheel,
    /// hidden city, airport, take-off.
    /// </summary>
    public static class DunesLevel
    {
        public const int TicketPrice = 40;

        public static readonly Interaction[] Interactions =
        {
            new Interaction
            {
                Name = "Amelie", Role = "traveller",
                Verb = new PhrasalVerb
                {
                    Base = "look", Past = "looked", Ing = "looking", Third = "looks", Particle = "forward",
                    Separable = false, Preposition = "to", PrepositionAlways = true, Meaning = "feel happy about something that is going to happen",
                    Rule = "After \"look forward to\", use a noun, a pronoun or an -ing form: \"I'm looking forward to the trip\", \"to it\", \"to flying\".",
                    Confusions =
                    {
                        { "for", "\"Look for\" means to try to find something." },
                        { "at", "\"Look at\" means to point your eyes at something." },
                        { "after", "\"Look after\" means to take care of someone." }
                    },
                    Synonyms = new[] { "excited", "happy", "wait" }
                },
                Turns = new[]
                {
                    new Turn
                    {
                        NpcLine = "Listen to the ocean! I love this place. So, tonight is your big adventure. How do you feel about it?",
                        Goal = "Say you are excited about the adventure.",
                        Gapped = "I'm l______ f______ t_ the adventure.",
                        Model = "I'm looking forward to the adventure.",
                        Objects = new[] { "adventure", "trip", "journey", "flying", "tonight" }
                    },
                    new Turn
                    {
                        NpcLine = "And then you leave by plane! Are you nervous about the flight?",
                        Goal = "Say no, you are excited about it. Use \"it\".",
                        Gapped = "No, I'm l______ f______ t_ it.",
                        Model = "No, I'm looking forward to it.",
                        Pronoun = "it"
                    }
                },
                Closing = "Good! Follow the lanterns down the steps and go on through the pine forest. Look for the man on stilts.",
                Review = new Transformation
                {
                    Original = "I'm excited about seeing you on Friday.", KeyWord = "FORWARD",
                    Before = "I'm", After = "you on Friday.",
                    Answers = new[] { "looking forward to seeing" }
                }
            },
            new Interaction
            {
                Name = "Bastien", Role = "shepherd on stilts", Then = StoryEvent.GetLantern,
                Verb = new PhrasalVerb
                {
                    Base = "turn", Past = "turned", Ing = "turning", Third = "turns", Particle = "on",
                    Separable = true, Meaning = "make a light or a machine start working",
                    Rule = "You can say \"turn on the lantern\" or \"turn the lantern on\". With a pronoun, only \"turn it on\" is correct.",
                    Confusions =
                    {
                        { "off", "\"Turn off\" means to make it stop." },
                        { "up", "\"Turn up\" means to make something louder or stronger." },
                        { "down", "\"Turn down\" means to make something quieter or weaker." },
                        { "in", "The small word for lights and machines is not \"in\"." }
                    },
                    Synonyms = new[] { "light", "start", "open", "switch" }
                },
                Turns = new[]
                {
                    new Turn
                    {
                        NpcLine = "Good evening from up here! Be careful, there are wild boar in this forest, and they don't like light. Here is a lantern.",
                        Goal = "Ask Bastien to make the lantern work.",
                        Gapped = "Can you t___ o_ the lantern, please?",
                        Model = "Can you turn on the lantern, please?",
                        Objects = new[] { "lantern", "light", "lamp" }
                    },
                    new Turn
                    {
                        NpcLine = "I can't reach it from my stilts! There is a button on the top.",
                        Goal = "Say OK, you will do it. Use \"it\".",
                        Gapped = "OK, I'll t___ it o_.",
                        Model = "OK, I'll turn it on.",
                        Pronoun = "it"
                    }
                },
                Closing = "Perfect. Now the boar will run from you. There is a secret tavern in the trees, off the path. Keep to the small red lamps.",
                Review = new Transformation
                {
                    Original = "Can you make the radio start, please?", KeyWord = "ON",
                    Before = "Can you", After = ", please?",
                    Answers = new[] { "turn on the radio", "turn the radio on" }
                }
            },
            new Interaction
            {
                Name = "Hugo", Role = "tavern keeper", Then = StoryEvent.TunnelToBeach,
                Verb = new PhrasalVerb
                {
                    Base = "get", Past = "got", Ing = "getting", Third = "gets", Particle = "on",
                    Separable = false, Meaning = "go onto a bus, a train, a plane or a big wheel",
                    Rule = "\"Get on\" never separates: \"get on the wheel\", \"get on it\". For a car or a taxi, say \"get in\".",
                    Confusions =
                    {
                        { "in", "\"Get in\" is for cars and taxis. For something big that carries many people, use a different small word." },
                        { "into", "\"Get into\" is for cars and small spaces." },
                        { "up", "\"Get up\" means to leave your bed." },
                        { "off", "\"Get off\" is the opposite: to leave a bus, a train or a wheel." }
                    },
                    Synonyms = new[] { "ride", "enter", "take", "board", "use" }
                },
                Turns = new[]
                {
                    new Turn
                    {
                        NpcLine = "Shh, close the door. Nobody finds this tavern by accident. What do you want?",
                        Goal = "Say you want to ride the big wheel.",
                        Gapped = "I want to g__ o_ the big wheel.",
                        Model = "I want to get on the big wheel.",
                        Objects = new[] { "wheel", "ride" }
                    },
                    new Turn
                    {
                        NpcLine = "Ha! The wheel is closed tonight, and the last ticket is mine. Why should I give it to you?",
                        Goal = "Offer to wash the glasses, and ask if you can ride then.",
                        Gapped = "If I wash the glasses, can I g__ o_?",
                        Model = "If I wash the glasses, can I get on?"
                    }
                },
                Closing = "Clean glasses for a ticket? Deal! Take the cellar door behind me. The old tunnel goes under the dune to the beach.",
                Review = new Transformation
                {
                    Original = "We boarded the train at six o'clock.", KeyWord = "GOT",
                    Before = "We", After = "the train at six o'clock.",
                    Answers = new[] { "got on" }
                }
            },
            new Interaction
            {
                Name = "Lea", Role = "big wheel", Then = StoryEvent.RideWheel,
                Verb = new PhrasalVerb
                {
                    Base = "look", Past = "looked", Ing = "looking", Third = "looks", Particle = "out",
                    Separable = false, Preposition = "for", PrepositionAlways = true, Meaning = "watch carefully, because you want to see something",
                    Rule = "\"Look out for\" has three parts that stay together: \"look out for the lights\", \"look out for it\".",
                    Confusions =
                    {
                        { "for", "\"Look for\" means to search for something. Here you sit still and watch carefully, so you need one more small word." },
                        { "at", "\"Look at\" is for something you can already see." },
                        { "after", "\"Look after\" means to take care of someone." },
                        { "up", "\"Look up\" means to find information." }
                    },
                    Synonyms = new[] { "see", "find", "watch", "search" }
                },
                Turns = new[]
                {
                    new Turn
                    {
                        NpcLine = "A ticket from Hugo? Then you must know about the hidden city. Its lights are dark for most people. You can only see it from the top.",
                        Goal = "Say you will watch carefully for the hidden city.",
                        Gapped = "I'll l___ o__ f__ the hidden city.",
                        Model = "I'll look out for the hidden city.",
                        Objects = new[] { "city", "town", "lights" }
                    },
                    new Turn
                    {
                        NpcLine = "Look to the east, over the dune and the forest. It only shows for a moment!",
                        Goal = "Say OK, you will watch for it. Use \"it\".",
                        Gapped = "OK, I'll l___ o__ f__ it.",
                        Model = "OK, I'll look out for it.",
                        Pronoun = "it"
                    }
                },
                Closing = "Then sit down and hold on. Up you go!",
                Review = new Transformation
                {
                    Original = "Watch carefully for the red sign on your left.", KeyWord = "OUT",
                    Before = "", After = "the red sign on your left.",
                    Answers = new[] { "look out for" }
                }
            },
            new Interaction
            {
                Name = "Ines", Role = "jacket stall", Money = 10,
                Verb = new PhrasalVerb
                {
                    Base = "look", Past = "looked", Ing = "looking", Third = "looks", Particle = "for",
                    Separable = false, Meaning = "try to find something",
                    Rule = "\"Look for\" never separates. The object always comes after \"for\": \"look for the bag\", \"look for it\". In a question, \"for\" goes at the end: \"What are you looking for?\"",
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
                        NpcLine = "Oh no, oh no. It was here a minute ago...",
                        Goal = "Ask Ines what she is trying to find.",
                        Gapped = "What are you l______ f__?",
                        Model = "What are you looking for?"
                    },
                    new Turn
                    {
                        NpcLine = "My blue bag! All my money is in it. I can't leave the stall.",
                        Goal = "Offer to help her find it. Use \"it\".",
                        Gapped = "I can help you l___ f__ it.",
                        Model = "I can help you look for it.",
                        Pronoun = "it"
                    }
                },
                Closing = "Thank you! Wait... is that it, by the well? You have good eyes. Here are ten euros.",
                Review = new Transformation
                {
                    Original = "Tom is trying to find his keys.", KeyWord = "LOOKING",
                    Before = "Tom", After = "his keys.",
                    Answers = new[] { "is looking for" }
                }
            },
            new Interaction
            {
                Name = "Marcel", Role = "baker", Money = 15,
                Verb = new PhrasalVerb
                {
                    Base = "pick", Past = "picked", Ing = "picking", Third = "picks", Particle = "up",
                    Separable = true, Meaning = "collect something that is ready for you",
                    Rule = "You can say \"pick up the boxes\" or \"pick the boxes up\". With a pronoun, only \"pick them up\" is correct.",
                    Confusions =
                    {
                        { "out", "\"Pick out\" means to choose something from a group." },
                        { "on", "\"Pick on\" means to be unkind to someone again and again." }
                    },
                    Synonyms = new[] { "collect", "get", "take", "bring" }
                },
                Turns = new[]
                {
                    new Turn
                    {
                        NpcLine = "I have a problem. Three boxes of flour are at the city gate, and my bread is in the oven.",
                        Goal = "Offer to collect the boxes for him.",
                        Gapped = "I can p___ u_ the boxes for you.",
                        Model = "I can pick up the boxes for you.",
                        Objects = new[] { "box", "boxes", "flour" }
                    },
                    new Turn
                    {
                        NpcLine = "Really? I'll pay you fifteen euros. But I need them soon.",
                        Goal = "Say you will collect them now. Use \"them\".",
                        Gapped = "No problem. I'll p___ them u_ now.",
                        Model = "No problem. I'll pick them up now.",
                        Pronoun = "them"
                    }
                },
                Closing = "You're fast! My bread is saved. Here are your fifteen euros.",
                Review = new Transformation
                {
                    Original = "I'll collect the tickets after lunch.", KeyWord = "UP",
                    Before = "I'll", After = "after lunch.",
                    Answers = new[] { "pick up the tickets", "pick the tickets up" }
                }
            },
            new Interaction
            {
                Name = "Rosa", Role = "keeper of the square", Money = 15, Then = StoryEvent.CartToAirport,
                Verb = new PhrasalVerb
                {
                    Base = "clean", Past = "cleaned", Ing = "cleaning", Third = "cleans", Particle = "up",
                    Separable = true, Meaning = "make a dirty or untidy place clean",
                    Rule = "You can say \"clean up the square\" or \"clean the square up\". With a pronoun, only \"clean it up\" is correct.",
                    Confusions =
                    {
                        { "out", "\"Clean out\" means to empty something, like a cupboard, and clean it." },
                        { "off", "\"Clean off\" means to remove dirt from a surface." }
                    },
                    Synonyms = new[] { "tidy", "wash", "sweep", "clear" }
                },
                Turns = new[]
                {
                    new Turn
                    {
                        NpcLine = "Look at this square after the party! Paper and cups everywhere, and I'm so tired.",
                        Goal = "Offer to make the square clean.",
                        Gapped = "I can c____ u_ the square for you.",
                        Model = "I can clean up the square for you.",
                        Objects = new[] { "square", "mess", "paper", "cups", "place", "everything" }
                    },
                    new Turn
                    {
                        NpcLine = "You are very kind. I can pay you fifteen euros, but I want to sleep soon.",
                        Goal = "Say you will do it now. Use \"it\".",
                        Gapped = "Don't worry. I'll c____ it u_ now.",
                        Model = "Don't worry. I'll clean it up now.",
                        Pronoun = "it"
                    }
                },
                Closing = "Beautiful! Here are fifteen euros. That makes forty, and a plane ticket costs forty. My brother's cart will take you to the airport!",
                Review = new Transformation
                {
                    Original = "We must tidy the kitchen before Mum comes home.", KeyWord = "UP",
                    Before = "We must", After = "before Mum comes home.",
                    Answers = new[] { "clean up the kitchen", "clean the kitchen up" }
                }
            },
            new Interaction
            {
                Name = "Nadia", Role = "check-in",
                Verb = new PhrasalVerb
                {
                    Base = "check", Past = "checked", Ing = "checking", Third = "checks", Particle = "in",
                    Separable = true, Preposition = "for", Meaning = "say you have arrived, or hand over your bag, at an airport",
                    Rule = "\"Check in\" can stand alone, or take \"for\": \"check in for the flight\". You can also \"check in a bag\" or \"check it in\".",
                    Confusions =
                    {
                        { "out", "\"Check out\" is what you do when you leave a hotel." },
                        { "up", "\"Check up on\" means to see if someone is all right." },
                        { "on", "\"Check on\" means to see if someone is all right." }
                    },
                    Synonyms = new[] { "register", "arrive", "enter" }
                },
                Turns = new[]
                {
                    new Turn
                    {
                        NpcLine = "Good evening! The last plane leaves tonight. How can I help you?",
                        Goal = "Say you would like to arrive officially for the flight.",
                        Gapped = "I'd like to c____ i_ for the flight.",
                        Model = "I'd like to check in for the flight.",
                        Objects = new[] { "flight", "plane", "it" }
                    },
                    new Turn
                    {
                        NpcLine = "Of course. I see you have one small bag.",
                        Goal = "Ask if you can give it to her for the plane. Use \"it\".",
                        Gapped = "Can I c____ it i_?",
                        Model = "Can I check it in?",
                        Pronoun = "it"
                    }
                },
                Closing = "All done. Now take this form to Camille, next to the red and white hut.",
                Review = new Transformation
                {
                    Original = "Guests must arrive at the hotel desk before ten.", KeyWord = "CHECK",
                    Before = "Guests must", After = "before ten.",
                    Answers = new[] { "check in" }
                }
            },
            new Interaction
            {
                Name = "Camille", Role = "ticket desk", Money = -40,
                Verb = new PhrasalVerb
                {
                    Base = "fill", Past = "filled", Ing = "filling", Third = "fills", Particle = "in",
                    Separable = true, Meaning = "write the information a form asks for",
                    Rule = "You can say \"fill in the form\" or \"fill the form in\". With a pronoun, only \"fill it in\" is correct.",
                    AlsoParticle = "out",
                    AlsoNote = "\"Fill out\" is also correct, and very common in American English. \"Fill in\" is more usual in Britain.",
                    Confusions =
                    {
                        { "up", "\"Fill up\" means to make something full, like a petrol tank." }
                    },
                    Synonyms = new[] { "complete", "write" }
                },
                Turns = new[]
                {
                    new Turn
                    {
                        NpcLine = "Hello! You have a form in your hand, and it's empty.",
                        Goal = "Ask if you need to complete the form now.",
                        Gapped = "Do I need to f___ i_ the form now?",
                        Model = "Do I need to fill in the form now?",
                        Objects = new[] { "form", "paper" }
                    },
                    new Turn
                    {
                        NpcLine = "Yes, please. The plane is almost ready. Do you need a pen?",
                        Goal = "Say you have a pen and you will complete it now. Use \"it\".",
                        Gapped = "I have a pen. I'll f___ it i_ now.",
                        Model = "I have a pen. I'll fill it in now.",
                        Pronoun = "it"
                    }
                },
                Closing = "Perfect. The ticket is forty euros... thank you! Your pilot is waiting by the plane.",
                Review = new Transformation
                {
                    Original = "You must complete this form before you park.", KeyWord = "IN",
                    Before = "You must", After = "before you park.",
                    Answers = new[] { "fill in this form", "fill this form in" }
                }
            },
            new Interaction
            {
                Name = "Malik", Role = "pilot", Then = StoryEvent.TakeOff,
                Verb = new PhrasalVerb
                {
                    Base = "take", Past = "took", Ing = "taking", Third = "takes", Particle = "off",
                    Separable = false, Meaning = "leave the ground and start to fly",
                    Rule = "A plane \"takes off\", with no object after it. Be careful: with clothes, \"take off\" means to remove them, and it does separate: \"take it off\".",
                    Confusions =
                    {
                        { "out", "\"Take out\" means to remove something from inside something." },
                        { "up", "\"Take up\" means to start a hobby." },
                        { "on", "\"Take on\" means to accept a job or a challenge." }
                    },
                    Synonyms = new[] { "leave", "go", "fly", "start", "depart" }
                },
                Turns = new[]
                {
                    new Turn
                    {
                        NpcLine = "Welcome! This is your plane. The sky is clear and the runway lights are on.",
                        Goal = "Ask what time the plane leaves the ground.",
                        Gapped = "What time do we t___ o__?",
                        Model = "What time do we take off?"
                    },
                    new Turn
                    {
                        NpcLine = "As soon as you are ready. Have you got everything?",
                        Goal = "Say you are ready, and suggest leaving the ground now.",
                        Gapped = "I'm ready. Let's t___ o__!",
                        Model = "I'm ready. Let's take off!"
                    }
                },
                Closing = "Then get on, sit down and look out of the window. Goodbye, hidden city!",
                Review = new Transformation
                {
                    Original = "The plane left the ground at midnight.", KeyWord = "TOOK",
                    Before = "The plane", After = "at midnight.",
                    Answers = new[] { "took off" }
                }
            }
        };
    }
}
