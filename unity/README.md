# Dunes of Arcachon

The first level of the phrasal verb game, set at night. The player leaves a walled town based on
Carcassonne, crosses the dune and comes down to an airfield and a big wheel on the shore. There are
five short typed conversations on the way.

| Stop | Character | Verb | What the second line practises |
| --- | --- | --- | --- |
| Town square | Hugo, food stall | pick up | pick **them** up |
| Town gate | Ines, jacket stall | try on | try **it** on |
| Crest | Malik, night flight guide | sign up (for) | no "for" without an activity |
| Airfield | Camille, airfield desk | fill in | fill **it** in |
| Big wheel | Lea, ticket hut | look for | look for **it**, never separated |

## Opening it

Add `unity/DunesOfArcachon` in Unity Hub and open it. The scene builds itself the first time, as
`Assets/Scenes/Dunes.unity`. Open that scene and press Play. **Dunes > Build scene** rebuilds it and
overwrites anything moved by hand.

## How it fits together

- `Assets/Scripts/Language` holds the dialogue (`Content.cs`) and the answer checking
  (`AnswerChecker.cs`). It doesn't use Unity, so `dotnet run` in `LanguageTests` tests it.
- `Assets/Scripts/World/DuneShape.cs` is the shape of the ground.
- `Assets/Editor/DuneLevelBuilder*.cs` places everything in the scene.
- `Assets/Shaders` and `NightLens.cs` make the night look: far lamps become soft discs, and the
  background falls out of focus in a conversation. They use the Built-in Render Pipeline.
- `Assets/Scripts/Game` is walking, talking and the review.

The characters' lines are scripted. No language model is connected yet, and no API key belongs in
this project: this repository is public, so model calls should go through the backend.
