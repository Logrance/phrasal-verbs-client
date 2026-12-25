import { useEffect, useRef, useState, type FormEvent } from "react";
import "@fontsource-variable/rethink-sans";
import "./practice.css";
import { stopVoice } from "./accents";
import FeedbackPanel from "./FeedbackPanel";
import { markAnswer } from "./marking";
import {
  loadProgress,
  NEW_ATTEMPT,
  newRound,
  nextPosition,
  saveProgress,
  type Attempt,
} from "./progress";
import { modelAnswer, modelSentence, QUESTIONS } from "./questions";

export default function PracticePage() {
  const [progress, setProgress] = useState(loadProgress);
  const answerRef = useRef<HTMLInputElement>(null);
  const resultRef = useRef<HTMLHeadingElement>(null);
  const panelRef = useRef<HTMLElement>(null);
  // Set by an action, then carried out once its result is on the page
  const moveFocus = useRef(false);
  const revealPanel = useRef(false);

  const { round, at, attempts } = progress;
  const questions = round.map((id) => QUESTIONS.find((q) => q.id === id)!);
  const question = at < questions.length ? questions[at] : null;
  const attempt = question ? attempts[question.id] : NEW_ATTEMPT;

  useEffect(() => saveProgress(progress), [progress]);
  useEffect(() => stopVoice, []);

  useEffect(() => {
    if (moveFocus.current)
      (answerRef.current ?? resultRef.current)?.focus({ preventScroll: true });
    if (revealPanel.current && matchMedia("(max-width: 820px)").matches)
      panelRef.current?.scrollIntoView({
        block: "nearest",
        behavior: matchMedia("(prefers-reduced-motion: reduce)").matches
          ? "auto"
          : "smooth",
      });
    moveFocus.current = false;
    revealPanel.current = false;
  });

  const goTo = (position: number) => {
    stopVoice();
    moveFocus.current = true;
    setProgress({ ...progress, at: position });
  };

  const startRound = (ids?: string[]) => {
    stopVoice();
    moveFocus.current = true;
    setProgress(newRound(ids));
  };

  const update = (changes: Partial<Attempt>) => {
    if (!question) return;
    setProgress({
      ...progress,
      attempts: { ...attempts, [question.id]: { ...attempt, ...changes } },
    });
  };

  const check = (event: FormEvent) => {
    event.preventDefault();
    if (!question || attempt.end) return;
    const marking = markAnswer(question, attempt.draft);
    moveFocus.current = true;
    revealPanel.current = true;
    update({
      checked: attempt.draft,
      ...(marking.counted && {
        first: attempt.first ?? marking.marks,
        end: marking.marks === 2 ? "solved" : null,
      }),
    });
  };

  const showHint = () => {
    moveFocus.current = true;
    update({ hints: attempt.hints + 1 });
  };

  const showAnswer = () => {
    moveFocus.current = true;
    revealPanel.current = true;
    update({ first: attempt.first ?? 0, end: "shown" });
  };

  const missed = questions.filter((q) => attempts[q.id].first !== 2);
  const score = round.reduce((sum, id) => sum + (attempts[id].first ?? 0), 0);
  const allDone = round.every((id) => attempts[id].end);

  return (
    <div className="practice">
      <header>
        <h1>Phrasal verb practice</h1>
        <nav aria-label="Questions" className="steps">
          {questions.map((q, i) => {
            const done = attempts[q.id].end !== null;
            return (
              <button
                key={q.id}
                type="button"
                className={done ? "done" : undefined}
                aria-current={i === at ? "step" : undefined}
                aria-label={`Question ${i + 1}${done ? ", finished" : ""}`}
                onClick={() => goTo(i)}
              >
                {i + 1}
              </button>
            );
          })}
        </nav>
        <a href="#/chat">Chat with the tutor</a>
      </header>

      <main>
        {question ? (
          <form className="task" onSubmit={check}>
            <p className="lead">{question.lead}</p>
            <p className="key">
              <span className="sr-only">Key word: </span>
              {question.key.toUpperCase()}
            </p>
            <p className="target">
              {question.before}{" "}
              <input
                ref={answerRef}
                aria-label="Missing words"
                autoComplete="off"
                autoCapitalize="off"
                autoCorrect="off"
                spellCheck={false}
                readOnly={attempt.end !== null}
                value={
                  attempt.end === "shown" ? modelAnswer(question) : attempt.draft
                }
                onChange={(e) => update({ draft: e.target.value })}
              />
              {question.after.startsWith(",") ? "" : " "}
              {question.after}
            </p>
            {attempt.end ? (
              <div className="row">
                <button
                  key="next"
                  type="button"
                  className="main"
                  onClick={() => goTo(nextPosition(progress))}
                >
                  {allDone ? "See your results" : "Next question"}
                </button>
              </div>
            ) : (
              <div className="row">
                <button key="check" type="submit" className="main">
                  Check answer
                </button>
                {attempt.hints < question.hints.length && (
                  <button key="hint" type="button" onClick={showHint}>
                    {attempt.hints ? "Another hint" : "Hint"}
                  </button>
                )}
                {(attempt.first !== null || attempt.hints > 0) && (
                  <button key="show" type="button" onClick={showAnswer}>
                    Show answer
                  </button>
                )}
              </div>
            )}
            {attempt.hints > 0 && !attempt.end && (
              <ul className="hints" aria-live="polite">
                {question.hints.slice(0, attempt.hints).map((hint) => (
                  <li key={hint}>{hint}</li>
                ))}
              </ul>
            )}
          </form>
        ) : (
          <section className="task">
            <h2 className="lead" ref={resultRef} tabIndex={-1}>
              Your score on the first try
            </h2>
            <p className="score">
              {score}/{round.length * 2}
            </p>
            <p className="small">
              Two marks per question. Corrections are not added.
            </p>
            <div className="row">
              {missed.length > 0 && (
                <button
                  type="button"
                  className="main"
                  onClick={() => startRound(missed.map((q) => q.id))}
                >
                  Practise the ones you missed
                </button>
              )}
              <button type="button" onClick={() => startRound()}>
                Start again
              </button>
            </div>
          </section>
        )}

        <aside ref={panelRef} aria-live="polite">
          {question ? (
            <FeedbackPanel
              key={question.id}
              question={question}
              attempt={attempt}
            />
          ) : missed.length > 0 ? (
            <>
              <h2>What to review</h2>
              <ul className="review">
                {missed.map((q) => (
                  <li key={q.id}>
                    <strong>{q.skill}</strong>
                    <br />
                    {modelSentence(q)}
                  </li>
                ))}
              </ul>
            </>
          ) : (
            <>
              <h2>Nothing to review</h2>
              <p>
                You got every question right on the first try. Say each sentence
                aloud before you move on.
              </p>
            </>
          )}
        </aside>
      </main>
    </div>
  );
}
