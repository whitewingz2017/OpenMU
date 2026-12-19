---
title: Configuration updates
sidebar_position: 3
description: Apply the configuration data updates which ship with new OpenMU versions.
---

# Configuration updates

**Navigation:** *Updates* — route `/config-updates`

For the Season 6 Flame area-damage repair, apply **Add Area Skill Settings**, version **4**,
after rebuilding the server, then restart the game server. This updates Flame and its
master variants to hit all eligible monsters within a small area, including monsters
on the same tile. The first hit is guaranteed for each eligible victim; the normal
damage calculation still applies. Upgrading from version 3 preserves settings for
other skills. Updating a mobile client alone does not update these persisted rules.

OpenMU is under active development, and new versions regularly bring changes to
the **game configuration data**: a corrected monster stat, a new drop item group,
a new plugin configuration, a fixed quest.

Your database keeps the configuration you initialized (and possibly customized),
so those changes cannot simply be applied by updating the software. Instead they
come as *configuration updates*, which you apply here.

The navigation menu shows a badge with the number of available updates, so you
notice them after an upgrade.

## Applying updates

The page lists every update which has not been applied to your database yet, with
its description. An update can also reappear with a new version (shown as
`v1 → v2`) when a previously installed update was extended — applying it brings
your database to the current state without duplicating anything.

* **Mandatory updates** are always applied and cannot be deselected — the server
  requires them.
* **Optional updates** can be selected or deselected individually, which lets you
  keep your own customizations where an update would overwrite them.

After the run, each update is marked as applied or, when something went wrong,
as failed.

:::warning[A restart is required]
The updates take effect after a restart of the server process. Until then, the
running server still works with the configuration it loaded at startup.
:::

## Safe-zone recovery

Version 2 of **Regenerations Refactor** enables automatic HP and MP recovery in
Season 6 safe zones without requiring a resting action or MU Helper. It adds a
3% recovery contribution to each resource's existing recovery interval. Existing
resting bonuses and recovery customizations are preserved when upgrading version
1. Apply the configuration update and restart the server to activate it.

The updated server also initializes newly created characters with their class's
calculated maximum HP and MP instead of fixed base resource values. Existing
characters retain their saved HP when logging in.

## Muun companion life

**Muun Companions v6** upgrades imported pets' one-life placeholder definitions
to 100 life, preserving other configured life values, item IDs and bonuses.
Apply it with players offline and restart the matching server. Existing copies
retain their current life; players can drag the configured repair jewel onto a
pet in Muun Inventory to fill the new maximum. Custom pet evolution
requires a configured base/evolved pair; cosmetic model names do not define one.

The matching client supports dragging pets to Main/Sub or empty collection
cells, dragging +0 duplicates onto the same species to level it up, and dragging
the configured repair jewel or evolution stone from the normal bag onto a Muun.
Deploy both rebuilt client and server for directed slot placement; this input
change does not require another schema or configuration update. Materials are
consumed only after server validation, and failed saves restore the items.

Pet slots use drag and drop without opening a tap menu. Fenrir, imported Fenrir
mounts and Dark Horse equip in the normal inventory's pet slot. They cannot be
deposited or equipped in Main/Sub Muun. Withdraw any legacy Muun mount to the bag
before equipping it in normal inventory; items are retained, and mounts awaiting
withdrawal grant no Muun bonuses. Deploy the rebuilt client and server for this
correction; no additional database or configuration update is needed.

**Set 315 Cosmetic Armor v13** corrects imported weapon class requirements.
Source placeholders that allowed unrelated classes are narrowed to the weapon's
family while retaining promotion requirements. Bows are Elf-only, scepters
DL-only, gloves RF-only, and summoner sticks/books Summoner-only. Apply while
players are offline, then restart the rebuilt server. Incompatible equipped
skins return to the bag without deletion; free bag space before applying.

## Preconditions

If the database is not installed yet, or a schema update is pending, this page
refers you to the [Setup page](setup.md) first — configuration updates are
applied on top of a current schema.

## Good practice

* Take a backup of your PostgreSQL database before applying updates to a server
  which has players on it.
* Read the descriptions. If an update touches something you customized (drop
  rates, monster stats), you may want to deselect it and merge the change
  yourself in the [game configuration](game-configuration.md).
* Apply updates during a maintenance window, since a restart is needed anyway.

**Set 315 Cosmetic Armor v14** moves ordinary pets to the small Gear companion
slot and reserves the large helper slot for mounts. Apply with players offline
and install the matching client. If the small slot is occupied, the old pet
returns to the bag; a full bag stops the migration without deleting items.
Muun equipment remains unchanged.

**Add Eclipse Phoenix** places one level 115 boss (monster 670) in Icarus at
(42, 231). It has 150,000 HP, casts Fire Ball and respawns five minutes after
defeat. Fresh Season Six worlds include it. For an existing world, install the
matching MuMain client and assets, select this optional update, apply it and
restart the game servers. Check that number 670 is free before applying the
update. The update preserves custom monsters and leaves Phoenix of Darkness
(77) and Ashwing (669) unchanged.

**Enable Eclipse Phoenix ground attack** gives monster 670 a growing ground
warning followed by a burst and delayed area damage. Fresh Season Six worlds
already include the attack. For an existing world, install the matching MuMain
client and assets, select this optional update, apply it and restart the game
servers. This update also adds the Phoenix spawn if it is missing.

**Add Ashwing** adds a level 110 phoenix at Icarus (47, 189) to Season Six.
It respawns after three minutes. Its Cinder Gale animation fans out embers and its attack damages its current target. Install the matching MuMain client and monster assets before enabling this optional update.

**Separate Excellent accessory drops** splits unrestricted Season Six monster Excellent groups into equipment and ring/pendant groups. Both start at your current group chance. The plugin's configuration button opens **Item drops**, filtered to **ExcellentAccessories**. Edit **Chance (%)** on each accessory group and save; 1 means 1%, and 0 disables that group's drops. Equipment chances stay separate. Explicit item lists and item-box drops keep their rules. After saving, reload configuration and restart the game servers.

**Configurable event reward boxes** gives the original fireworks-only standalone
Firecracker (14:63) the rewards of Box of Luck +2, including its zen fallback.
It preserves existing customized Firecracker reward lists. After installing the
rebuilt server and admin panel, apply the schema update in Setup first, then this
optional configuration update and restart. Item Drops shows Firecracker, Heart
of Love, Silver Medal, Gold Medal and Box of Heaven by name with per-group Luck,
skill, normal option and Excellent option controls.
