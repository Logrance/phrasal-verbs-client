import { useState, useSyncExternalStore } from "react";
import {
  hasDeviceVoice,
  onVoicesChanged,
  playVoice,
  voiceFor,
} from "./voice";
import { markAnswer, toWords, type WordMark } from "./marking";
import { type Attempt } from "./progress";
import { modelSentence, type Question } from "./questions";

function Words({ words }: { words: WordMark[] }) {
  // A crossed-out word already shows where the gap is
  const visible = words.filter(
    (w, i) =>
      w.kind !== "missing" ||
      (words[i - 1]?.kind !== "wrong" && words[i + 1]?.kind !== "wrong")
  );
  return (
    <ul className="words">
      {visible.map(({ kind, word }, i) => (
        <li key={i} className={kind}>
          {kind === "missing" ? (
            "missing"
          ) : (
            <>
              <span aria-hidden="true">{kind === "right" ? "✓ " : "✕ "}</span>
              <span className="sr-only">
                {kind === "right" ? "Right: " : "Wrong: "}
              </span>
              {word}
            </>
          )}
        </li>
      ))}
    </ul>
  );
}

function Listen({ question }: { question: Question }) {
  const [failed, setFailed] = useState(false);
  const deviceVoice = useSyncExternalStore(onVoicesChanged, hasDeviceVoice);
  const voice = voiceFor(question.id, deviceVoice);
  const sentence = modelSentence(question);

  const play = () => {
    setFailed(false);
    playVoice(voice, sentence).catch((err) => {
      // Pressing play again interrupts the clip, which is not a failure
      if (err instanceof DOMException && err.name === "AbortError") return;
      console.error("Playback failed", err);
      setFailed(true);
    });
  };

  return (
    <>
      <h3>Hear the sentence</h3>
      <p>{sentence}</p>
      {voice.kind === "none" ? (
        <p className="small">
          This device has no British voice. Try Chrome, Edge or Safari.
        </p>
      ) : (
        <div className="row">
          <button type="button" onClick={play}>
            Listen
          </button>
        </div>
      )}
      {failed && <p>That recording could not be played. Please try again.</p>}
    </>
  );
}

interface Props {
  question: Question;
  attempt: Attempt;
}

export default function FeedbackPanel({ question, attempt }: Props) {
  if (attempt.end) {
    const solved = attempt.end === "solved";
    return (
      <>
        <h2>
          {!solved
            ? "Here is the answer"
            : attempt.first === 2
              ? "Two marks, first time"
              : "You got there"}
        </h2>
        {solved && (
          <Words
            words={toWords(attempt.draft).map((word) => ({
              kind: "right",
              word,
            }))}
          />
        )}
        <p>{question.why}</p>
        <p className="small">{question.note}</p>
        <Listen question={question} />
        <h3>In conversation</h3>
        <div className="talk">
          {question.talk.map((line) => (
            <p key={line}>{line}</p>
          ))}
        </div>
      </>
    );
  }

  if (attempt.checked === null)
    return (
      <>
        <h2>Same meaning, new words</h2>
        <ul>
          <li>Use two to five words.</li>
          <li>Include the key word and do not change it.</li>
          <li>Keep every idea from the first sentence.</li>
        </ul>
        <p className="small">
          If something is wrong, you will see which words work and get a clue.
          The answer stays hidden until you ask for it.
        </p>
      </>
    );

  const marking = markAnswer(question, attempt.checked);
  if (!marking.counted)
    return (
      <>
        <h2>Not marked yet</h2>
        <p>{marking.clue}</p>
        <p className="small">This does not count as a try.</p>
      </>
    );

  return (
    <>
      <h2>
        {marking.marks ? "Halfway: 1 of 2 marks" : "Not yet: 0 of 2 marks"}
      </h2>
      <Words words={marking.words} />
      <p>{marking.clue}</p>
      <p className="small">Change your answer and check it again.</p>
    </>
  );
}
