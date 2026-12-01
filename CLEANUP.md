# Combat: what's left to clean up

Things that are weak because they were copied from the web version rather than designed
for Unity, or that cost more than they should. Strike items off as they're done.

## The field (BattleScene) — the biggest one

- Figures and ground move at different speeds: a walk slides the enemies about 1000 px but
  pans the backdrop only (picture width − 1920) / walks px, so everyone skates. One camera
  should move over the art, each enemy standing at a real spot on it.
- The 2.5D projection (camHeight, horizon, focal, depths) exists only because the web drew
  its ground procedurally. Over a painted backdrop it's ten numbers producing three
  positions and sizes. Place figures in pixels on the art instead.
- Editing a figure in the prefab does nothing: BattleScene overwrites every figure's
  position, size, corners, label and rings at runtime (the trap the backdrop had).
- During a walk every figure is re-sized every frame (shapes and text rebuilt). Sizes
  belong in the prefabs; a walk should only move a container.
- The Combo counter's place is computed from the projection, not an object you place.
- Defeated enemies stay as invisible objects for the rest of the location.

## Data still typed into code

- Colors: the accent, panel and line colors are retyped across BattleView, HpBar, Board,
  BattleFx and the build scripts. One shared palette.
- End turn's normal look (#ffffff0f fill, white border) is hard-coded in BattleView instead
  of read from the prefab.
- The zoomed card's tag order (owner, own tags, keywords, categories, damage / support) is
  fixed in BattleView.
- Enemy names come from the keys locations.<id>.minion / .boss; enemies have no ids or
  data of their own yet.
- cards.json "sfx" (sounds) is a web leftover: nothing reads it. Decide where sounds live
  (probably beside fx, per attack, plus a default per keyword).

## Visual effects (HitEffect)

- Only hits have an effect slot. Cards that don't attack (runes, Tailwind) and the moment a
  card lands have none yet; add a play effect the same way (by card id, then by tag).
- There's no example effect; the first real one should also show how to pool its pieces.
- Thunderbolt names fx "thunder" (it was the web's sky strike); no effect has that name yet.

## Performance

- Each hand card's live numbers need a simulated play on a copy of the fight. They're
  cached until the fight changes (Combat.Version), but every change still copies the fight
  once per card. One copy per change could serve the whole hand.
- The damage preview copies the fight again on every hover change.
- Combat.Clone copies every list with LINQ; each card play allocates a formula reader, and
  each action allocates its event list.
- CardOf / SlotOf in BattleView are LINQ searches, called many times per redraw.
- The zoomed card's side panel is built from new objects on every zoom.
- The HP bar rebuilds its label string every frame while it animates.
- The game data is parsed twice (the battle and the gallery each load their own).
- The eight SVG backdrops are still imported (at 2160 × 1215) though nothing uses them now.

## Smaller things

- Buttons and hand cards get their fade components (CanvasGroup) added at runtime instead
  of having them in the prefab.
- The zoomed card's side panel is built in code, so it can't be styled in the prefab.
- Opening a battle changes the EventSystem's drag threshold for the whole game.
- The battle switches the top bar's tokens pill on and off itself; the top bar should.
- The BattleTest scene is a copy of Game with the maps removed; changes to Game's top bar
  don't reach it.
- Playing changes the dynamic font atlases (Assets/Fonts/*.asset show as modified).
- Fast mode, sounds, the settings' give-up button, the shop and the relic bar aren't in
  the Unity battle yet.
