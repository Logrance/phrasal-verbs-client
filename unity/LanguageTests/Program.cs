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

// Look forward to
Say(0, 0, "", Verdict.Empty);
Say(0, 0, "I'm really looking forward to flying!", Verdict.Correct);
Say(0, 0, "I look forward to it", Verdict.Correct);
Say(0, 0, "I'm looking forward to fly", Verdict.NeedsIng);
Say(0, 0, "I'm looking forward the adventure", Verdict.MissingPreposition);
Say(0, 0, "I'm look forward to the adventure", Verdict.NeedsIng);
Say(0, 0, "I'm looking for the adventure", Verdict.WrongParticle);
Say(0, 0, "I'm very excited", Verdict.UsedSynonym);
Say(0, 1, "No, I'm looking forward it", Verdict.MissingPreposition);
Say(0, 1, "Not at all, I'm looking forward to it", Verdict.Correct);

// Turn on
Say(1, 0, "Could you turn the lantern on for me?", Verdict.Correct);
Say(1, 0, "Can you turn off the lantern?", Verdict.WrongParticle);
Say(1, 1, "OK, I'll turn on it", Verdict.PronounOrder);
Say(1, 1, "Yes, I will turn it on", Verdict.Correct);

// Get on
Say(2, 0, "I'd like to get on the wheel please", Verdict.Correct);
Say(2, 0, "I want get on the wheel", Verdict.MissingTo);
Say(2, 0, "I want to get in the wheel", Verdict.WrongParticle);
Say(2, 0, "I want to ride the big wheel", Verdict.UsedSynonym);
Say(2, 1, "I've got no money, but I can wash the glasses. Can I get on then?", Verdict.Correct);
Say(2, 1, "If I wash the glasses, can I getting on?", Verdict.NeedsBaseForm);

// Look out for
Say(3, 0, "OK, I will look out for its lights", Verdict.Correct);
Say(3, 0, "I'll look for the hidden city", Verdict.WrongParticle);
Say(3, 0, "I'll look out the hidden city", Verdict.MissingPreposition);
Say(3, 1, "I'll look out it for", Verdict.MissingPreposition);
Say(3, 1, "Sure, I'll look out for it", Verdict.Correct);

// Look for
Say(4, 0, "Are you looking for something?", Verdict.Correct);
Say(4, 0, "What are you look for?", Verdict.NeedsIng);
Say(4, 1, "Can I help you look it for?", Verdict.CannotSeparate);
Say(4, 1, "I can look for your bag", Verdict.UsePronoun);

// Pick up
Say(5, 0, "I can pick the boxes up", Verdict.Correct);
Say(5, 0, "I can picking up the boxes", Verdict.NeedsBaseForm);
Say(5, 0, "I don't want to pick up the boxes", Verdict.Negative);
Say(5, 0, "I can pick the boxes", Verdict.MissingParticle);
Say(5, 1, "I'll pick up them now", Verdict.PronounOrder);

// Clean up
Say(6, 0, "Shall I clean up this mess?", Verdict.Correct);
Say(6, 0, "I can clean up", Verdict.MissingObject);
Say(6, 1, "I'll clean up it now", Verdict.PronounOrder);

// Check in
Say(7, 0, "I want to check in for the last flight", Verdict.Correct);
Say(7, 0, "I'd like to check in the flight", Verdict.MissingPreposition);
Say(7, 1, "Could I check it in, please?", Verdict.Correct);
Say(7, 1, "Can I check in it?", Verdict.PronounOrder);
Say(7, 1, "Can I check in my bag?", Verdict.UsePronoun);

// Fill in
Say(8, 0, "Should I fill the form in now?", Verdict.Correct);
Say(8, 0, "Do I need to fill out the form?", Verdict.Correct);
Say(8, 0, "Do I need to fill up the form?", Verdict.WrongParticle);
Say(8, 0, "Hello there", Verdict.NoVerb);
Say(8, 1, "I\u2019ve got one, I\u2019ll fill it in now", Verdict.Correct);
Say(8, 1, "I'll fill in it now", Verdict.PronounOrder);

// Take off
Say(9, 0, "When does the plane take off?", Verdict.Correct);
Say(9, 0, "When does the plane takes off?", Verdict.NeedsBaseForm);
Say(9, 0, "What time does the plane leave?", Verdict.UsedSynonym);
Say(9, 1, "Yes, I'm ready to take off!", Verdict.Correct);

int earned = 0;
foreach (var it in DunesLevel.Interactions)
{
    earned += it.Money;
    Expect(earned >= 0, "the player can always pay: " + it.Name);
}
Expect(earned == 0, "the jobs pay for exactly one ticket");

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
