# Adaptive equipment AI — EX-Fill Zone

This layer adjusts existing fictional game behavior, not real-world equipment performance. Panda BT, perception, navigation, enemy loot, damage, medical systems and player controls are unchanged.

## Runtime inputs
- Health Ratio: normalized current enemy HP.
- Armor Ratio: current combined effective protection divided by reference cap 0.8.
- Ammo Ratio: loaded rounds divided by active magazine capacity.
- Has Reload Reserve: existing transaction can reload the active weapon (includes internal reservoirs). It means usable now, not all ammo owned.
- Active Weapon Role: Close (SMG/SG game class), Standard (AR), Precision (AWP), Neutral (fallback).
- Confidence Score: 60% health, 25% protection, 15% supply; supply is loaded ratio plus 0.4 when reload available, capped at 1.

## Behavior
Cautious below 0.42, Confident above 0.78, otherwise Balanced; 0.06 hysteresis on exit. Critical HP threshold 0.2. Existing no-ammo and reload branches take precedence. Critical state overrides aggressive movement but does not disable all shooting. The original archetype settings remain the baseline. No knowledge of player inventory is used. Debug values update during visible combat decisions. Enable Log Tactical Changes to see transitions in Console. Disable Adaptive Equipment to compare baseline with adaptive mode. Use same enemy archetype and comparable initial state for A/B.

## Test
1. Enter Prototype_01, confirm compile and four archetypes' original identity.
2. Select enemy root and inspect EnemyCombatTactics runtime values during combat.
3. Compare same archetype with different health and armor; observe score and attitude, including critical health and armor deterioration.
4. Let enemy spend ammunition, reload and swap weapons; check ammo ratio and reload availability change. If no usable ammo, existing retreat rule remains.
5. Compare Close/Standard/Precision game role on equipped weapon; watch effective preferred distance. Change role temporarily in Inspector and restore it after test.
6. Lose line of sight and regain it; verify existing investigation/search still works and adaptation resumes.
7. Check loot integrity, medical hotbar, player combat and no new gameplay exceptions.
8. Toggle Adaptive Equipment off to compare. No enemy healing or new perception logic in this iteration.
