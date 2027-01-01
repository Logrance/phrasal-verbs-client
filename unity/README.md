# Dunes of Arcachon

A phrasal verb adventure, set at night in one connected world. The player has to find a way onto a
plane and take off. Ten people help or pay them along the way, in short typed conversations.

| Stop | Character | Verb | What happens next |
| --- | --- | --- | --- |
| Dunes, by the ocean | Amelie, traveller | look forward to | |
| Pine forest | Bastien, on stilts | turn on | You get a lantern, and the wild boar run from it |
| Secret tavern | Hugo, keeper | get on | A tunnel under the dune to the beach |
| Big wheel | Lea | look out for | A ride, and the hidden city lights up |
| Hidden city | Ines, jacket stall | look for | You earn €10 |
| Hidden city | Marcel, baker | pick up | You earn €15 |
| Hidden city | Rosa, keeper of the square | clean up | You earn €15, and a cart to the airport |
| Airport | Nadia, check-in | check in | |
| Airport | Camille, ticket desk | fill in | You pay €40 for the ticket |
| Airport | Malik, pilot | take off | You take off |

Verbs that needed help come back at the end as key word transformations.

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

To test a build without playing it, start the app with `-autoplay FOLDER`. It goes through the whole
story, saves screenshots in the folder and quits.

The characters' lines are scripted. No language model is connected yet, and no API key belongs in
this project: this repository is public, so model calls should go through the backend.
