/**
 * RP recordings by question id. Each clip says the question's model sentence
 * and needs a licence that covers the app. For example, with files in
 * public/audio:
 *   "look-forward-to": "/audio/look-forward-to.mp3",
 */
export const CLIPS: Record<string, string> = {};

export type Voice =
  | { kind: "clip"; url: string }
  | { kind: "device" }
  | { kind: "none" };

/** The device's British voice stands in until there is a recording. */
export function voiceFor(
  questionId: string,
  hasDeviceVoice: boolean,
  clips: Record<string, string> = CLIPS
): Voice {
  const url = clips[questionId];
  if (url) return { kind: "clip", url };
  return { kind: hasDeviceVoice ? "device" : "none" };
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
