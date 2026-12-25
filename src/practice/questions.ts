/** A clue shown when the learner's normalised answer matches the pattern. */
export type Rule = [pattern: RegExp, clue: string];

export type Question = {
  id: string;
  /** The first sentence, whose meaning the learner has to keep. */
  lead: string;
  key: string;
  /** Changed forms of the key word, which the exam does not allow. */
  keyForms: RegExp;
  /** The second sentence, either side of the gap. */
  before: string;
  after: string;
  /** Accepted answers, model answer first. "|" splits the two one-mark halves. */
  answers: string[];
  skill: string;
  hints: [string, string];
  why: string;
  note: string;
  talk: [string, string];
  /** Checked in order, and the first match wins. */
  rules: Rule[];
};

export const QUESTIONS: Question[] = [
  {
    id: "look-forward-to",
    lead: "Sara is really excited about seeing her cousins again.",
    key: "forward",
    keyForms: /^forwards$/,
    before: "Sara is really",
    after: "her cousins again.",
    answers: ["looking forward|to seeing"],
    skill: "-ing after “look forward to”",
    hints: [
      "You need a phrasal verb that means to feel happy about something in the future.",
      "It has three parts: look + FORWARD + a preposition. Then think about the form of “see”.",
    ],
    why: "In “look forward to”, the word “to” is a preposition, so the next verb takes -ing. The same happens with “be used to” and “object to”.",
    note: "Common in emails too: “I look forward to hearing from you” is formal, and “Looking forward to it!” is friendly.",
    talk: [
      "Are you coming on Saturday?",
      "Of course! I’ve been looking forward to it all week.",
    ],
    rules: [
      [
        /to see$/,
        "You found the phrasal verb. After “look forward to”, the next verb is not an infinitive, because this “to” is a preposition. Which form follows a preposition?",
      ],
      [
        /^look forward/,
        "The gap comes after “is really”, so the first verb needs its continuous form.",
      ],
      [
        /forward (seeing|see|for|at)/,
        "A small word is missing or wrong straight after “forward”. Which preposition belongs there?",
      ],
    ],
  },
  {
    id: "run-out-of",
    lead: "We have no coffee left, so I’ll go to the shop.",
    key: "run",
    keyForms: /^(ran|runs|running)$/,
    before: "We",
    after: "coffee, so I’ll go to the shop.",
    answers: ["have run|out of"],
    skill: "present perfect for a result now",
    hints: [
      "You need a phrasal verb that means to use all of something, so none is left.",
      "It has three parts, and the result matters now, so choose the tense carefully.",
    ],
    why: "The coffee is finished now, so the present perfect shows a past action with a present result. The past participle of “run” is “run”.",
    note: "With no object, drop “of”: “The coffee has run out.” For people it is always “run out of something”.",
    talk: ["Fancy a coffee?", "I’d love one, but we’ve run out of milk."],
    rules: [
      [
        /\bran\b/,
        "The meaning is right, but “ran” changes the key word. Use RUN exactly as it is, in a tense that links the past to now.",
      ],
      [
        /^run out/,
        "The phrasal verb is right. Now add an auxiliary verb before it to show that this has a result now.",
      ],
      [
        /^are/,
        "“Are running out of” means there is still a little left. Here there is none, so the action is complete.",
      ],
      [
        /^had/,
        "“Had run” sets this before another past moment. The first sentence is about now.",
      ],
      [
        /run out$|out (from|off)/,
        "Look at the end of your answer. When you name the thing that is finished, which preposition links it to “run out”?",
      ],
    ],
  },
  {
    id: "get-on-with",
    lead: "My brother and I have always had a good relationship.",
    key: "got",
    keyForms: /^(get|gets|getting|gotten)$/,
    before: "My brother and I have always",
    after: "each other.",
    answers: ["got on|well with", "got along|well with"],
    skill: "adverbs with phrasal verbs",
    hints: [
      "You need a phrasal verb that means to have a friendly relationship.",
      "Keep the idea of “good”, but it now describes a verb. Then add the preposition before “each other”.",
    ],
    why: "“Good” describes the noun “relationship”. When you change to a verb, you need the adverb “well”.",
    note: "“Get on” is more common in British English, and “get along” in American English. Both are accepted here.",
    talk: [
      "What’s your new flatmate like?",
      "Lovely, actually. We get on really well.",
    ],
    rules: [
      [
        /\bgood\b/,
        "“Good” is an adjective, so it describes nouns. Here you are describing a verb. Which adverb do you need?",
      ],
      [
        /^got (on|along) with$/,
        "The phrasal verb is right, but the first sentence says a good relationship. Which word keeps that idea?",
      ],
      [/well$/, "Nearly there. A preposition is missing before “each other”."],
      [
        /got up|got over|got by/,
        "That particle gives a different meaning. Which one do you use for a friendly relationship?",
      ],
    ],
  },
  {
    id: "turn-down",
    lead: "This music is really loud. Could you make it quieter, please?",
    key: "down",
    keyForms: /^downwards?$/,
    before: "This music is really loud. Would you mind",
    after: ", please?",
    answers: [
      "turning|it down",
      "turning|the music down",
      "turning|the volume down",
      "turning|down the music",
      "turning|down the volume",
      "turning|this music down",
    ],
    skill: "pronoun position in phrasal verbs",
    hints: [
      "You need the phrasal verb you use for volume controls.",
      "Two things to check: the verb form after “mind”, and where “it” goes.",
    ],
    why: "After “would you mind”, use -ing. When the object is a pronoun, it goes between the verb and the particle: “turn it down”, never “turn down it”.",
    note: "“Turn down” also means to refuse: “She turned down the job.” The same position rule applies: “She turned it down.”",
    talk: ["Is the telly bothering you?", "A bit. Could you turn it down?"],
    rules: [
      [
        /down it$/,
        "Look at the word order. When the object is a pronoun such as “it”, where does it go in a phrasal verb like this?",
      ],
      [
        /^(to )?turn\b/,
        "You found the phrasal verb. Now check the verb form after “would you mind”.",
      ],
      [
        /^(turning|putting) down$/,
        "This verb needs an object. What should the person make quieter?",
      ],
      [
        /^putting/,
        "“Put down” usually means to place something on a surface. Which verb do you use for a volume control?",
      ],
      [
        /^keeping/,
        "“Keep it down” asks people to be less noisy. For the volume of music, use a different verb.",
      ],
      [
        /^making|^make/,
        "Try a phrasal verb. Which verb goes with DOWN for a volume control?",
      ],
    ],
  },
  {
    id: "put-up-with",
    lead: "I’m not willing to tolerate that kind of behaviour.",
    key: "put",
    keyForms: /^(puts|putting|putted)$/,
    before: "I refuse",
    after: "that kind of behaviour.",
    answers: ["to put|up with"],
    skill: "verb patterns: refuse + to",
    hints: [
      "You need a three-part phrasal verb that means to accept something annoying.",
      "“Refuse” is followed by a particular verb form.",
    ],
    why: "“Refuse” takes the infinitive with “to”. “Put up with” always keeps its three words together, even with a pronoun: “put up with it”.",
    note: "“Tolerate” sounds more formal. In conversation, people nearly always say “put up with”.",
    talk: ["How do you put up with that noise?", "Honestly? Headphones."],
    rules: [
      [
        /\bputting\b/,
        "That is the right phrasal verb, but the key word must stay as PUT. What form follows “refuse”?",
      ],
      [
        /^put/,
        "The phrasal verb is there, but something small is missing before it. What form follows “refuse”?",
      ],
      [
        /put up$/,
        "“Put up” alone means to raise something or give someone a bed. A third word gives the meaning “tolerate”.",
      ],
      [
        /put (with|on|off|out|up (to|for|by))/,
        "Check the two small words after “put”. This phrasal verb has three parts.",
      ],
    ],
  },
  {
    id: "call-off",
    lead: "They had to cancel the match because of the heavy rain.",
    key: "off",
    keyForms: /^of$/,
    before: "The match",
    after: "because of the heavy rain.",
    answers: ["had to be|called off"],
    skill: "passive with “had to”",
    hints: [
      "You need a phrasal verb that means to cancel.",
      "The match did not do the action, so you need a passive. Keep the idea of “had to”.",
    ],
    why: "“The match” receives the action, so use the passive: had to + be + past participle.",
    note: "“Call off” means cancel, and “put off” means move to a later date. The two are easy to mix up.",
    talk: [
      "Weren’t you playing tennis today?",
      "We were, but we had to call it off. Look at the weather!",
    ],
    rules: [
      [
        /\bput\b/,
        "“Put off” means to move something to a later date. The match is not going to happen at all. Which verb goes with OFF for that?",
      ],
      [
        /^(was|has been|had been|got) called off/,
        "The phrasal verb and the passive are right. But the first sentence says they had to do it. Keep that idea.",
      ],
      [
        /^had to call off/,
        "This makes the match do the cancelling. Someone cancelled it, so which form do you need after “had to”?",
      ],
      [
        /^had to be call off/,
        "A passive needs a past participle. Check the form of “call”.",
      ],
      [
        /cancel/,
        "“Cancel” has no particle. Replace it with the phrasal verb that uses OFF.",
      ],
      [
        /^must/,
        "“Must” does not work for the past. Use the same past form as the first sentence.",
      ],
    ],
  },
];

export const modelAnswer = (question: Question) =>
  question.answers[0].replace("|", " ");

export const modelSentence = (question: Question) => {
  const space = question.after.startsWith(",") ? "" : " ";
  return `${question.before} ${modelAnswer(question)}${space}${question.after}`;
};
