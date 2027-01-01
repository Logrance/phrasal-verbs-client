using System;
using Dunes.Language;
using Dunes.World;

int failed = 0, run = 0;
void Expect(bool ok, string what) { run++; if (!ok) { failed++; Console.WriteLine("FAIL " + what); } }
void Say(int person, int turn, string text, Verdict expected)
{
    var it = DunesLevel.Interactions[person];
    var got = AnswerChecker.Check(text, it.Turns[turn], it.Verb);
    Expect(got.Verdict == expected, $"{it.Verb.Name}/{turn + 1} \"{text}\": expected {expected}, got {got.Verdict} ({got.Message})");
}

foreach (var it in DunesLevel.Interactions)
{
    foreach (var turn in it.Turns)
        Expect(AnswerChecker.Check(turn.Model, turn, it.Verb).Ok, "model answer: " + turn.Model);
    foreach (var answer in it.Review.Answers)
        Expect(AnswerChecker.CheckTransformation(answer.ToUpperInvariant() + ".", it.Review), "review: " + answer);
}

// Fill in
Say(3, 0, "", Verdict.Empty);
Say(3, 0, "Should I fill the form in now?", Verdict.Correct);
Say(3, 0, "Do I have to fill it in now?", Verdict.Correct);
Say(3, 0, "Do I need to fill out the form?", Verdict.Correct);
Say(3, 0, "Do I need to fill up the form?", Verdict.WrongParticle);
Say(3, 0, "Do I need to fill the form?", Verdict.MissingParticle);
Say(3, 0, "Do I need to complete the form?", Verdict.UsedSynonym);
Say(3, 0, "Hello there", Verdict.NoVerb);
Say(3, 0, "Do I need to filled in the form?", Verdict.NeedsBaseForm);
Say(3, 0, "Do I need fill in the form?", Verdict.MissingTo);
Say(3, 0, "Do I need to fill in now?", Verdict.MissingObject);
Say(3, 1, "I\u2019ve got one, I\u2019ll fill it in now", Verdict.Correct);
Say(3, 1, "I'll fill in it now", Verdict.PronounOrder);
Say(3, 1, "I'll fill in the form now", Verdict.UsePronoun);

// Pick up
Say(0, 0, "I ordered some sandwiches. I'm here to pick them up.", Verdict.Correct);
Say(0, 0, "I'd like to pick my order up please", Verdict.Correct);
Say(0, 0, "I'm picking up my lunch", Verdict.Correct);
Say(0, 0, "I want to picking up my sandwiches", Verdict.NeedsBaseForm);
Say(0, 0, "I'm pick up my sandwiches", Verdict.NeedsIng);
Say(0, 0, "I don't want to pick up my sandwiches", Verdict.Negative);
Say(0, 0, "I'm here to collect my sandwiches", Verdict.UsedSynonym);
Say(0, 1, "OK, I will pick up them in five minutes", Verdict.PronounOrder);
Say(0, 1, "I'll come back and pick them up in five minutes", Verdict.Correct);

// Try on
Say(1, 0, "Can I try this on first?", Verdict.Correct);
Say(1, 0, "Could I try the jacket on?", Verdict.Correct);
Say(1, 0, "Can I try the jacket?", Verdict.MissingParticle);
Say(1, 1, "Thank you, I'll try on it", Verdict.PronounOrder);
Say(1, 1, "Thanks, let me try it on", Verdict.Correct);

// Sign up
Say(2, 0, "I want to sign up for it!", Verdict.Correct);
Say(2, 0, "I'd like to sign up the flight", Verdict.MissingPreposition);
Say(2, 0, "I'd like to sign in for the flight", Verdict.WrongParticle);
Say(2, 0, "I'd like to sign up", Verdict.MissingObject);
Say(2, 1, "Could my friend sign up as well?", Verdict.Correct);
Say(2, 1, "Can my friend signs up too?", Verdict.NeedsBaseForm);

// Look for
Say(4, 0, "I looking for my bag", Verdict.MissingBe);
Say(4, 0, "I'm look for my bag", Verdict.NeedsIng);
Say(4, 0, "I am looking at my bag", Verdict.WrongParticle);
Say(4, 0, "No, I can't find my bag. I've been looking for it.", Verdict.Correct);
Say(4, 1, "Can you help me look it for?", Verdict.CannotSeparate);
Say(4, 1, "I can't find it, can you help me to look for it?", Verdict.Correct);
Say(4, 1, "Can you help me look for my bag?", Verdict.UsePronoun);

// The whole route must be walkable: the player's slope limit is 55 degrees.
float steepest = 0, steepestX = 0, steepestZ = 0;
for (float z = -150; z <= 120; z += 2)
    for (float x = -138; x < 300; x += 0.5f)
    {
        float east = (DuneShape.Height(x + 0.5f, z) - DuneShape.Height(x, z)) / 0.5f;
        float north = (DuneShape.Height(x, z + 0.5f) - DuneShape.Height(x, z)) / 0.5f;
        float slope = (float)Math.Sqrt(east * east + north * north);
        if (slope > steepest) { steepest = slope; steepestX = x; steepestZ = z; }
    }
double degrees = Math.Atan(steepest) * 180 / Math.PI;
Expect(degrees < 50, $"steepest slope is {degrees:0} degrees at {steepestX}, {steepestZ}");
Expect(Math.Abs(DuneShape.MeshHeight(8, 4) - DuneShape.Height(8, 4)) < 0.001f, "the mesh height matches at a grid point");
Expect(Math.Abs(DuneShape.Height(-104, -70) - DuneShape.Height(-90, -140)) < 0.01f, "the airfield is level");
Expect(Math.Abs(DuneShape.Height(235, 0) - DuneShape.Height(190, 50)) < 0.01f, "the town is level");

Console.WriteLine($"{run - failed} of {run} passed. Steepest slope {degrees:0} degrees.");
return failed == 0 ? 0 : 1;
