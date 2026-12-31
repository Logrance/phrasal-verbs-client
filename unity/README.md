# Dunes of Arcachon

The first level of the phrasal verb game. The player walks from a car park, through the pines and
over the dune to the sea, and has five short typed conversations on the way.

| Stop | Character | Verb | What the second line practises |
| --- | --- | --- | --- |
| Car park | Camille | fill in | fill **it** in |
| Snack bar | Hugo | pick up | pick **them** up |
| Foot of the steps | Ines | try on | try **them** on |
| Crest | Malik | sign up (for) | no "for" without an activity |
| Beach | Lea | look for | look for **it**, never separated |

## Opening it

Add `unity/DunesOfArcachon` in Unity Hub and open it. The scene builds itself the first time, as
`Assets/Scenes/Dunes.unity`. Open that scene and press Play. **Dunes > Build scene** rebuilds it and
overwrites anything moved by hand.

## How it fits together

- `Assets/Scripts/Language` holds the dialogue (`Content.cs`) and the answer checking
  (`AnswerChecker.cs`). It doesn't use Unity, so `dotnet run` in `LanguageTests` tests it.
- `Assets/Scripts/World/DuneShape.cs` is the shape of the ground.
- `Assets/Editor/DuneLevelBuilder.cs` places everything in the scene.
- `Assets/Scripts/Game` is walking, talking and the review.

The characters' lines are scripted. No language model is connected yet, and no API key belongs in
this project: this repository is public, so model calls should go through the backend.
