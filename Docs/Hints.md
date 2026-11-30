# Hints (draft for team review)

When a card lands in the wrong slot, it flies back to the hand. Then **the helper the card belongs to** walks up to the window, faces the player and gestures, and a speech bubble pops up over their head. Robo turns part way toward the window and points at them with the arm on that side. They go back to strolling when that card is placed correctly, or after 10 seconds.

**The bubble shows the hint text** (team call, Nov 30; it showed "..." before). The lines are kept short so they're big enough to read through the window. The voice-over will say the hint too, once a teammate has recorded it.

## How it works in Unity

| What | Where |
|---|---|
| The hint lines and voice clips | `Assets/_Project/Data/HintBook.asset`. Select it and edit it in the Inspector. Each card has a **Clue**, a **Helping Hand**, and a voice clip slot for each. |
| Showing "..." instead of the text | Untick **Show Text** on the HintBook. Lines that are empty always show "...". |
| People outside the window | `World/TownPeople` in the Game scene: a grassy terrace with a path, about 4.3–5.8 m from the seat. Only this game's helpers are out there (3 in Quick play, 6 in Full); there are no extra townsfolk, so it doesn't feel crowded. They stroll well past both edges of the window, so only some are in view at a time, and they stop now and then and sometimes turn to look in. When one of a helper's cards goes in its right slot, that helper stops, turns to the window, gestures and nods (if they're out of view, they first hurry to the edge of the window). At the end of the round they all face the window and nod. |
| Code | `HintGiver.cs` (picks the helper and the line), `TownWalker.cs` (walking, talking, the bubble), `HintBook.cs` (the data), `AiSuggestion.cs` (an AI card's helper and hint key), `RoboController.PointAt` |
| Rebuilding | **Community Helpers → Update Game Table (Cards, Progress, Robo, People)**. The builder (`TownPeopleBuilder.cs`) never overwrites a line in the HintBook, so edits are kept. It only adds a draft line for a card the book doesn't have yet. |
| Testing in the editor | In Play mode, **H** gives a hint for a random card. **O** drops a card on a wrong slot, which also triggers the hint. |

The characters are [Kenney Mini Characters](https://kenney.nl/assets/mini-characters-1) (CC0), in `Assets/_Project/ThirdParty/Kenney/mini-characters`. Who plays whom:

| Helper | Character |
|---|---|
| Firefighter | `worker` (the yellow hard hat is recolored red), carries a fire extinguisher |
| Doctor | `female-e` (white coat), carries a red medical case |
| Librarian | `male-e` (glasses), carries a stack of books |
| Police officer | `male-c` (blue cap and uniform), carries a crossing-guard STOP sign |
| Teacher | `female-d` (blazer), carries an apple |
| Mail carrier | `female-c` (blue shirt, red bag strap), carries a parcel |

## The lines

Each card has two hints:

- **Hint 1 (clue):** the first time the card goes in the wrong place. It says what the helper does with the card, but not where it goes.
- **Hint 2 (helping hand):** if the same card goes wrong again. It says which helper the card belongs to.

The hints are written for ages 5–8, to be read aloud: short, simple words, no more than 9 words (most are 5–7). The helper is the one talking, so they say "I" and "my".

**To review:** these are drafts (shortened Nov 30). They're in the HintBook asset, so make the real edits there. Updating this doc as well keeps both in step.

### Firefighter

| Card | Hint 1 (clue) | Hint 2 (helping hand) |
|---|---|---|
| Hose (tool) | I spray water with this! | My hose! Put it with the firefighter. |
| Fire station (workplace) | My fire truck waits here! | My fire station! Put it with the firefighter. |

### Doctor

| Card | Hint 1 (clue) | Hint 2 (helping hand) |
|---|---|---|
| Stethoscope (tool) | I hear your heartbeat with this! | My stethoscope! Put it with the doctor. |
| Hospital (workplace) | Sick people get better here! | My hospital! Put it with the doctor. |

### Librarian

| Card | Hint 1 (clue) | Hint 2 (helping hand) |
|---|---|---|
| Book (tool) | I help kids find stories like this! | My book! Put it with the librarian. |
| Library (workplace) | I work with lots of books here! | My library! Put it with the librarian. |

### Police officer

| Card | Hint 1 (clue) | Hint 2 (helping hand) |
|---|---|---|
| Badge (tool) | I wear this to keep you safe! | My badge! Put it with the police officer. |
| Police station (workplace) | My police car parks here! | My station! Put it with the police officer. |

### Teacher

| Card | Hint 1 (clue) | Hint 2 (helping hand) |
|---|---|---|
| Whiteboard (tool) | I write on this for my class! | My whiteboard! Put it with the teacher. |
| School (workplace) | Kids come here to learn! | My school! Put it with the teacher. |

### Mail carrier

| Card | Hint 1 (clue) | Hint 2 (helping hand) |
|---|---|---|
| Mailbag (tool) | I carry letters in this! | My mailbag! Put it with the mail carrier. |
| Post office (workplace) | Letters get sorted here! | My post office! Put it with the mail carrier. |

### AI Suggestion cards

The helper the card is about gives the hint. A **true** card's hints come when it's thrown in the discard tray or put on another helper's lane. A **false** card's hints come when it's put on any lane instead of the discard tray.

| Card says | Key | Hint 1 (clue) | Hint 2 (helping hand) |
|---|---|---|---|
| A firefighter uses a fire hydrant (true) | `Firefighter/AI` | That's true! I use fire hydrants! | It's true! Put it with the firefighter. |
| A doctor works at a hospital clinic (true) | `Doctor/AI` | That's true! I work at a hospital! | It's true! Put it with the doctor. |
| A librarian helps you find books (true) | `Librarian/AI` | That's true! I help you find books! | It's true! Put it with the librarian. |
| A police officer works at the police station (true) | `PoliceOfficer/AI` | That's true! I work at the police station! | It's true! Put it with the police officer. |
| A teacher teaches students using a whiteboard (true) | `Teacher/AI` | That's true! I teach with a whiteboard! | It's true! Put it with the teacher. |
| A mail carrier carries mail in a mail bag (true) | `MailCarrier/AI` | That's true! I carry a mail bag! | It's true! Put it with the mail carrier. |
| A firefighter works at school (false) | `Firefighter/AI/School` | I don't work at a school! | Silly AI! Put it in the discard. |
| A doctor uses a mail bag (false) | `Doctor/AI/MailBag` | I don't use a mail bag! | Silly AI! Put it in the discard. |
| A librarian puts out fires (false) | `Librarian/AI/Fires` | I don't put out fires! | Silly AI! Put it in the discard. |
| A police officer works at the post office (false) | `PoliceOfficer/AI/PostOffice` | I don't work at the post office! | Silly AI! Put it in the discard. |
| A police officer helps you find books (false) | `PoliceOfficer/AI/Books` | The librarian helps find books, not me! | Silly AI! Put it in the discard. |
| A mail carrier works at a hospital (false) | `MailCarrier/AI/Hospital` | I don't work at a hospital! | Silly AI! Put it in the discard. |
| A mail carrier works at a library (false) | `MailCarrier/AI/Library` | I don't work at a library! | Silly AI! Put it in the discard. |

## Not written yet

- **A false AI card about the teacher:** there's no art for one yet.
- **Helper cards:** these are already locked in their lanes, so they never need a hint.

## Main Menu

Three helpers (the firefighter, the doctor and the police officer) also stroll past the Main Menu's window, carrying their things. There are no hints there. To update an existing menu scene, use **Community Helpers → Update Main Menu (Robo, How to Play, People)**.
