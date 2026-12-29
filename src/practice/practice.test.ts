import { describe, expect, it } from "vitest";
import { markAnswer } from "./marking";
import { newRound, nextPosition } from "./progress";
import { QUESTIONS } from "./questions";
import { voiceFor } from "./voice";

const mark = (id: string, answer: string) =>
  markAnswer(QUESTIONS.find((q) => q.id === id)!, answer);

describe("markAnswer", () => {
  it.each(
    QUESTIONS.flatMap((q) => q.answers.map((a) => [q.id, a.replace("|", " ")]))
  )("gives %s two marks for “%s”", (id, answer) => {
    expect(mark(id, answer)).toMatchObject({ counted: true, marks: 2 });
  });

  it("ignores case, spacing, punctuation and short forms", () => {
    expect(mark("run-out-of", " ’VE run  out of. ")).toMatchObject({ marks: 2 });
  });

  it.each([
    ["look-forward-to", "looking forward to see", 1, "follows a preposition"],
    ["look-forward-to", "looking foward to seeing", 0, "spelling of “foward”"],
    ["look-forward-to", "lookin forward to seeing", 1, "spelling of “lookin”"],
    ["run-out-of", "have ran out of", 0, "changes the key word"],
    ["get-on-with", "got on good with", 1, "Which adverb"],
    ["turn-down", "turning down it", 1, "word order"],
    ["put-up-with", "put up with", 1, "What form follows"],
    ["call-off", "was called off", 1, "had to"],
    ["call-off", "had to be put off", 1, "later date"],
    ["get-on-with", "got on very very well with", 0, "That is 6 words"],
  ])("%s: “%s” gets %i with a clue", (id, answer, marks, clue) => {
    const result = mark(id, answer);
    expect(result).toMatchObject({ counted: true, marks });
    expect(result.clue).toContain(clue);
  });

  it.each([
    ["", "Write your answer"],
    ["is really looking forward to seeing", "before the gap"],
    ["looking forward to seeing her cousins", "after the gap"],
  ])("does not count “%s” as a try", (answer, clue) => {
    const result = mark("look-forward-to", answer);
    expect(result.counted).toBe(false);
    expect(result.clue).toContain(clue);
  });
});

describe("voiceFor", () => {
  it("prefers a recording, then the device voice", () => {
    const clips = { recorded: "a.mp3" };
    expect(voiceFor("recorded", true, clips)).toEqual({
      kind: "clip",
      url: "a.mp3",
    });
    expect(voiceFor("new", true, clips).kind).toBe("device");
    expect(voiceFor("new", false, clips).kind).toBe("none");
  });
});

describe("nextPosition", () => {
  it("returns to skipped questions, then ends at the results", () => {
    const progress = { ...newRound(["a", "b"]), at: 1 };
    progress.attempts.b = { ...progress.attempts.b, end: "solved" };
    expect(nextPosition(progress)).toBe(0);
    progress.attempts.a = { ...progress.attempts.a, end: "shown" };
    expect(nextPosition(progress)).toBe(2);
  });
});
