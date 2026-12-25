import { useState, useSyncExternalStore } from "react";
import {
  ACCENTS,
  hasDeviceVoice,
  onVoicesChanged,
  playVoice,
  voiceFor,
  type AccentId,
  type Voice,
} from "./accents";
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

function voiceNote(accent: AccentId, voice: Voice) {
  if (voice.kind === "clip") return null;
  if (voice.kind === "device")
    return "This is your device’s British voice, which is close to RP.";
  return accent === "rp"
    ? "This device has no British voice. Try Chrome, Edge or Safari."
    : "No recording yet, so there is nothing to play for this accent.";
}

function Listen({ question }: { question: Question }) {
  const [accentId, setAccentId] = useState<AccentId>("rp");
  const [failed, setFailed] = useState(false);
  const deviceVoice = useSyncExternalStore(onVoicesChanged, hasDeviceVoice);
  const accent = ACCENTS.find((a) => a.id === accentId)!;
  const sentence = modelSentence(question);
  const note = voiceNote(
    accentId,
    voiceFor(accentId, question.id, deviceVoice)
  );

  const choose = (id: AccentId) => {
    setAccentId(id);
    setFailed(false);
    playVoice(voiceFor(id, question.id, deviceVoice), sentence).catch((err) => {
      // Starting another voice interrupts this one, which is not a failure
      if (err instanceof DOMException && err.name === "AbortError") return;
      console.error("Playback failed", err);
      setFailed(true);
    });
  };

  return (
    <>
      <h3>Hear the sentence in a UK accent</h3>
      <p>{sentence}</p>
      <div className="row accents">
        {ACCENTS.map(({ id, name }) => (
          <button
            key={id}
            type="button"
            aria-pressed={id === accentId}
            onClick={() => choose(id)}
          >
            {name}
          </button>
        ))}
      </div>
      <p>{accent.tip}</p>
      {note && <p className="small">{note}</p>}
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
