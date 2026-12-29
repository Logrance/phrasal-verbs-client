import { QUESTIONS } from "./questions";

export type Attempt = {
  draft: string;
  /** The answer that was last checked, which the feedback describes. */
  checked: string | null;
  hints: number;
  /** Marks for the first counted try. */
  first: number | null;
  end: "solved" | "shown" | null;
};

export type Progress = {
  /** Question ids in this round. A retry round holds only the missed ones. */
  round: string[];
  /** Position in the round. One past the end shows the results. */
  at: number;
  attempts: Record<string, Attempt>;
};

const STORAGE_KEY = "sentence-transformation";

export const NEW_ATTEMPT: Attempt = {
  draft: "",
  checked: null,
  hints: 0,
  first: null,
  end: null,
};

export const newRound = (
  round: string[] = QUESTIONS.map((q) => q.id)
): Progress => ({
  round,
  at: 0,
  attempts: Object.fromEntries(round.map((id) => [id, NEW_ATTEMPT])),
});

/** The next unfinished question after this one, wrapping, or the results. */
export function nextPosition({ round, at, attempts }: Progress) {
  const open = round.flatMap((id, i) => (attempts[id].end ? [] : [i]));
  return open.find((i) => i > at) ?? open[0] ?? round.length;
}

/** Starts again if the saved round no longer fits the question set. */
export function loadProgress(): Progress {
  try {
    const saved: Progress | null = JSON.parse(
      localStorage.getItem(STORAGE_KEY) ?? "null"
    );
    if (
      saved &&
      saved.round.length > 0 &&
      saved.round.every(
        (id) => saved.attempts[id] && QUESTIONS.some((q) => q.id === id)
      ) &&
      saved.at >= 0 &&
      saved.at <= saved.round.length
    )
      return saved;
  } catch {
    // Storage is blocked or holds something unreadable
  }
  return newRound();
}

export function saveProgress(progress: Progress) {
  try {
    localStorage.setItem(STORAGE_KEY, JSON.stringify(progress));
  } catch {
    // Practice still works, it just is not remembered
  }
}
