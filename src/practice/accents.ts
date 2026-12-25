/** UK accents in the order learners meet them. */
export const ACCENTS = [
  {
    id: "rp",
    name: "RP",
    tip: "The usual reference accent in dictionaries and coursebooks. The words “bath” and “father” share a long vowel, and “r” is silent in “forward”.",
  },
  {
    id: "estuary",
    name: "Estuary",
    tip: "Heard around London and the South East. Listen for “l” at the end of a word turning into a “w” sound, so “call” is close to “caw”, and for a soft catch in the throat in place of a final “t”.",
  },
  {
    id: "mle",
    name: "MLE",
    tip: "Multicultural London English. Listen for “th” in words like “them” sounding like “d”, and for shorter, steadier vowels in words like “face” and “go”.",
  },
  {
    id: "scouse",
    name: "Scouse",
    tip: "Liverpool. Listen for the “k” in words like “back”, which can sound like the end of Scottish “loch”, and for a lively rise and fall.",
  },
  {
    id: "manc",
    name: "Mancunian",
    tip: "Manchester. “Cup” and “put” share a vowel for many speakers. Listen for the end of words like “happy”, which is more open, close to “happeh”.",
  },
  {
    id: "brum",
    name: "Brummie",
    tip: "Birmingham. Listen for the vowel in “price”, which moves towards the one in “choice”, and for sentences that often fall in pitch.",
  },
  {
    id: "geordie",
    name: "Geordie",
    tip: "Newcastle. Listen for long, steady vowels in “face” and “go”, and for a catch in the throat with “p”, “t” and “k” in the middle of words like “happy”.",
  },
] as const;

export type AccentId = (typeof ACCENTS)[number]["id"];

/** Audio URLs by accent, then by question id. */
export type Clips = Partial<Record<AccentId, Record<string, string>>>;

/**
 * Add recordings here. Each clip says the question's model sentence and needs
 * a licence that covers the app. For example, with files in public/audio:
 *   rp: { "look-forward-to": "/audio/rp/look-forward-to.mp3" },
 */
export const CLIPS: Clips = {};

export type Voice =
  | { kind: "clip"; url: string }
  | { kind: "device" }
  | { kind: "none" };

/** The device's British voice stands in for RP until there is a recording. */
export function voiceFor(
  accent: AccentId,
  questionId: string,
  hasDeviceVoice: boolean,
  clips: Clips = CLIPS
): Voice {
  const url = clips[accent]?.[questionId];
  if (url) return { kind: "clip", url };
  return { kind: accent === "rp" && hasDeviceVoice ? "device" : "none" };
}

const synth = typeof window === "undefined" ? undefined : window.speechSynthesis;
let audio: HTMLAudioElement | null = null;

const deviceVoice = () =>
  synth?.getVoices().find((v) => v.lang.replace("_", "-") === "en-GB");

export const hasDeviceVoice = () => deviceVoice() !== undefined;

/** Browsers load their voices late, so the UI has to listen for them. */
export function onVoicesChanged(callback: () => void) {
  synth?.addEventListener?.("voiceschanged", callback);
  return () => synth?.removeEventListener?.("voiceschanged", callback);
}

export function stopVoice() {
  synth?.cancel();
  audio?.pause();
  audio = null;
}

/** Rejects if the clip cannot be loaded or played. */
export async function playVoice(voice: Voice, sentence: string) {
  stopVoice();
  if (voice.kind === "none") return;
  if (voice.kind === "clip") {
    audio = new Audio(voice.url);
    await audio.play();
    return;
  }
  const utterance = new SpeechSynthesisUtterance(sentence);
  utterance.voice = deviceVoice() ?? null;
  utterance.lang = "en-GB";
  utterance.rate = 0.95;
  synth?.speak(utterance);
}
