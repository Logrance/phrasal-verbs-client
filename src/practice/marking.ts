import { type Question } from "./questions";

/** "missing" marks a place where the answer needs a word it does not have. */
export type WordMark = { kind: "right" | "wrong" | "missing"; word: string };

export type Marking =
  /** The learner made a slip with the format, so it does not count as a try. */
  | { counted: false; clue: string }
  | { counted: true; marks: 0 | 1 | 2; words: WordMark[]; clue: string };

const MAX_WORDS = 5;

/** Splits text into lower-case words, with short forms written out in full. */
export const toWords = (text: string): string[] =>
  text
    .toLowerCase()
    .replace(/[’‘`]/g, "'")
    .replace(/can't/g, "cannot")
    .replace(/won't/g, "will not")
    .replace(/n't\b/g, " not")
    .replace(/'ve\b/g, " have")
    .replace(/'re\b/g, " are")
    .replace(/'ll\b/g, " will")
    .replace(/[^a-z' ]+/g, " ")
    .split(/\s+/)
    .filter(Boolean);

/** Aligns two word lists on their longest common subsequence. */
function align(given: string[], wanted: string[]) {
  const length = Array.from({ length: given.length + 1 }, () =>
    Array<number>(wanted.length + 1).fill(0)
  );
  for (let i = given.length - 1; i >= 0; i--) {
    for (let j = wanted.length - 1; j >= 0; j--) {
      length[i][j] =
        given[i] === wanted[j]
          ? 1 + length[i + 1][j + 1]
          : Math.max(length[i + 1][j], length[i][j + 1]);
    }
  }

  const words: WordMark[] = [];
  let i = 0;
  let j = 0;
  while (i < given.length || j < wanted.length) {
    if (i < given.length && j < wanted.length && given[i] === wanted[j]) {
      words.push({ kind: "right", word: given[i] });
      i++;
      j++;
    } else if (
      i < given.length &&
      (j === wanted.length || length[i + 1][j] >= length[i][j + 1])
    ) {
      words.push({ kind: "wrong", word: given[i++] });
    } else {
      words.push({ kind: "missing", word: wanted[j++] });
    }
  }
  return { matches: length[0][0], words };
}

function editDistance(a: string, b: string) {
  let row = Array.from({ length: b.length + 1 }, (_, j) => j);
  for (let i = 1; i <= a.length; i++) {
    const next = [i];
    for (let j = 1; j <= b.length; j++) {
      next[j] = Math.min(
        row[j] + 1,
        next[j - 1] + 1,
        row[j - 1] + (a[i - 1] === b[j - 1] ? 0 : 1)
      );
    }
    row = next;
  }
  return row[b.length];
}

/** Which side of the gap the answer repeats printed words from, if any. */
function repeatedSide(question: Question, answer: string) {
  const before = toWords(question.before);
  const after = toWords(question.after);
  if (before.some((_, i) => answer.startsWith(before.slice(i).join(" ") + " ")))
    return "before";
  if (after.some((_, i) => answer.endsWith(" " + after.slice(0, i + 1).join(" "))))
    return "after";
  return null;
}

/**
 * Marks an answer out of two and explains the mistake without giving the
 * answer away. How the two marks are split is our own estimate, not an
 * official Cambridge scheme.
 */
export function markAnswer(question: Question, text: string): Marking {
  const given = toWords(text);
  const answer = given.join(" ");

  if (!given.length)
    return { counted: false, clue: "Write your answer in the gap first." };

  const repeated = repeatedSide(question, answer);
  if (repeated)
    return {
      counted: false,
      clue: `Write only the missing words. Your answer repeats a word that is already printed ${repeated} the gap.`,
    };

  const accepted = question.answers.map((a) => {
    const halves = a.split("|");
    const words = halves.join(" ").split(" ");
    return { halves, words, aligned: align(given, words) };
  });

  if (accepted.some((a) => a.words.join(" ") === answer))
    return {
      counted: true,
      marks: 2,
      words: given.map((word) => ({ kind: "right", word })),
      clue: "",
    };

  const closest = accepted.reduce((best, a) => {
    const gain = a.aligned.matches - best.aligned.matches;
    return gain > 0 || (gain === 0 && a.words.length < best.words.length)
      ? a
      : best;
  });
  const { words, matches } = closest.aligned;
  const wrong = words.filter((w) => w.kind === "wrong").map((w) => w.word);
  const missing = words.filter((w) => w.kind === "missing").map((w) => w.word);

  const hasKey = given.includes(question.key);
  const validLength = given.length > 1 && given.length <= MAX_WORDS;
  const halfRight = closest.halves.some((half) =>
    ` ${answer} `.includes(` ${half} `)
  );

  const clue = () => {
    const typo = wrong.find((w) =>
      missing.some((m) => m.length > 5 && editDistance(w, m) === 1)
    );
    if (typo)
      return `Check the spelling of “${typo}”. Spelling has to be correct in this part of the exam.`;

    const rule = question.rules.find(([pattern]) => pattern.test(answer));
    if (rule) return rule[1];

    const key = question.key.toUpperCase();
    if (!hasKey)
      return given.some((w) => question.keyForms.test(w))
        ? `You changed the key word. Use ${key} exactly as it is printed.`
        : `Your answer needs the key word ${key}, exactly as it is printed.`;
    if (given.length > MAX_WORDS)
      return `That is ${given.length} words. The limit is five, and a short form such as “we’ve” counts as two.`;
    if (!missing.length)
      return "All the right words are there, with something extra. Take out what is crossed out.";
    if (!wrong.length)
      return "What you wrote fits so far. Something is missing where you see the dashed box.";
    return matches > 1
      ? "Part of this works. Keep the words with a tick and rethink the crossed-out part."
      : "This does not match the meaning yet. Open a hint to find the phrasal verb, then build the grammar around it.";
  };

  return {
    counted: true,
    marks: hasKey && validLength && halfRight ? 1 : 0,
    words,
    clue: clue(),
  };
}
