---
title: Game configuration
sidebar_position: 7
description: Edit rates, items, monsters, maps, drops and everything else about the game world.
---

# Game configuration

**Navigation:** *Configuration* (drop-down menu)

Everything about the game world is stored in the database as configuration data,
and all of it can be edited here. The drop-down groups the most-used parts of the
configuration into their own pages; below that you always have the full
configuration tree as a fallback.

:::warning[Changes need a reload]
Most configuration data is loaded when a game server starts. After a change, use
**Reload configuration and restart all game servers** on the
[Servers page](servers.md), or restart the server process.
:::

## System

Route `edit-config/…SystemConfiguration/`

The system settings are **not** part of the game configuration — they apply to
the server process itself.

| Setting | Meaning |
|---|---|
| IP resolver | How the server determines the address it reports to the game client: `Auto`, `Public`, `Local`, `Loopback` or `Custom`. See [Connect a game client](../getting-started/game-client.md#disconnects-after-selecting-a-server). |
| IP resolver parameter | The fixed IP or host name, when the resolver is `Custom` |
| Auto start | Start the listeners of all servers when the process starts. Only applies to the all-in-one startup — distributed processes always start their listeners. |
| Auto update schema | Update the database schema automatically at startup. Only applies to the all-in-one startup; in a distributed deployment the update is started manually on the [Setup page](setup.md). |
| Read console input | Whether the all-in-one process reacts to commands typed in its console |
| Time zone id | The time zone used to interpret the time-of-day entries of periodic event schedules (invasions, Blood Castle, Devil Square, …). IANA ids such as `Europe/Warsaw` are recommended; when empty or unresolvable, UTC is used. |

These settings can also be given as
[start parameters or environment variables](../deployment/startup-parameters.md),
which take precedence over what is configured here.

The custom C# client's **Event Timer** (main menu or **H**) displays the next
scheduled events for the connected game server. It uses the active periodic
plugins' timetables, preparation delays, and allowed server lists. Empty
timetables and events restricted to other servers are omitted. The window
refreshes every 15 seconds while open and counts down using the server's UTC
reference time, so changing the device clock does not change the timers.
Install the updated server and client together; an older server cannot answer
the new timer request.

## Game clients

Route `edit-config-grid/…GameClientDefinition/`

The client versions your server knows: version bytes, description, and the
protocol/serializer which is used for them. A connect server and the endpoints of
a game server each reference one of these definitions, which is how one server
can serve several client versions on different ports.

## General

Route `edit-config/…GameConfiguration/{id}/hide-collections`

The settings of the game configuration itself, without its (huge) collections.
This is where the values live which most server operators want to change:

* **Rates** — experience rate, master experience rate
* **Levels** — maximum level, maximum master level, minimum monster level for
  master experience
* **Money and items** — maximum inventory/vault money, whether monsters drop
  money, item drop duration, maximum item option level on drop, excellent item
  drop level delta
* **Characters** — maximum characters per account, character name regex,
  maximum password length, maximum party size
* **Formulas** — the experience formula and master experience formula
* **Misc** — info range, recovery interval, letter settings, durability
  consumption

## Monsters

Route `edit-config-grid/…MonsterDefinition/`

All monsters and NPCs with their attributes (health, defense, damage, movement
speed, attack range), the attribute set used for battle, their drops, their
intelligence (AI) and their merchant/quest role.

## Merchant stores

Route `merchants`

A more comfortable editor for NPC merchants: pick a merchant and edit the items
it offers with the graphical item storage editor instead of the generic form.

## Character classes

Route `edit-config-grid/…CharacterClass/`

Stat attributes and their growth per level, level requirements, the evolution
path from one class to the next, the home map, and the stat point gain per level.

Set **Level Requirement By Creation** on the base class to require an existing
character on the same account to reach that normal level. For example, set it to
`400` on **Summoner**. Once an existing character meets the requirement, the
Summoner button becomes available at character selection. A saved class unlock
or character card cannot waive a positive level requirement. Rage Fighter uses
its own [creation level setting](plugins.md#rage-fighter-creation-level).

## Skills

Route `edit-config-grid/…Skill/`

Damage, mana and ability cost, range, target restrictions, the classes which can
learn a skill, the master skill definitions and their dependencies.

In Season 6, Multi Shot fires four projectiles across a cone. An enemy can
take more than one hit when the projectile lanes overlap on its tile.

## Items

Route `edit-config-grid/…ItemDefinition/`

Item definitions with their requirements, level tables, possible options, sockets
and the classes which may equip them. Items use a dedicated editor with a
graphical representation instead of the plain generic form.

Under **Base Power Up Attributes**, click **Edit** beside a bonus to view its
current base value, target attribute, aggregate type and optional bonus table.
Click **Save** on that form to apply the edit.

For equipment, select the minimum class in each eligible promotion chain under
**Qualified Characters**. Selecting Dark Knight also allows Blade Knight and
Blade Master. Selecting Blade Knight allows Blade Knight and Blade Master.
Other class families need their own entry.

To rename an item in the game, open its definition and edit the default
**Name**. For example, change armor `8:44` to **Goku (Super Saiyan)**.
After the game server loads the saved configuration, players on updated
TwinMU clients see the name when they next enter the game. The rename
applies to every copy of that item and keeps its existing options and level.
Items with level-specific names continue to use their client naming rules.

## Item options, option types and item sets

The game configuration menu provides separate entries for these lists:

* **Item options** (`edit-config-grid/…ItemOptionDefinition/`): available item
  bonuses, their effects and level-dependent values.
* **Item option types** (`edit-config-grid/…ItemOptionType/`): categories such as
  excellent or ancient options.
* **Item set groups** (`edit-config-grid/…ItemSetGroup/`): item set names, member
  items and set bonuses.

Each entry opens the existing configuration grid, where entries can be inspected
and edited without navigating through the full configuration.

## Item drops

Route `edit-item-drops`

All drops on one page: the drop item groups of maps, monsters, quests and boxes,
the drop chances per monster, the randomly dropped items and the item option
chances. See [Item drops](item-drops.md).

## Drop item groups

Route `edit-config-grid/…DropItemGroup/`

Which items drop with which chance, as generic grid. Groups can be assigned to a
map or to a monster, which is how the drop tables are composed. The
[Item drops](item-drops.md) page is usually more comfortable.

:::tip[Changing drop rates]
The chance of a group is a value between 0 and 1. The chances of all groups which
apply to a monster are added up, and one of them is selected per drop — so
increasing one group's chance lowers the chance that nothing drops, and once the
sum exceeds 1, it lowers the share of all other groups. See
[How drops are determined](item-drops.md#how-drops-are-determined).
:::

## Game maps

Route `edit-config-grid/…GameMapDefinition/`

Maps with their number, name, terrain, safe zone, level requirements, monster
spawn areas, enter and exit gates, and the battle zone of event maps.

The spawn areas and gates are much easier to edit graphically — an edit page of a
map links to the [map editor](map-editor.md).

## Mini games

Route `edit-config-grid/…MiniGameDefinition/`

Blood Castle, Devil Square, Chaos Castle, Illusion Temple and the other events:
entry requirements, ticket items, the spawn waves, rewards and the schedule at
which they start. The time-of-day entries are interpreted in the time zone
configured under [System](#system).

## Warp list

Route `edit-config-grid/…WarpInfo/`

The entries of the in-game warp list: index, name, target gate, level requirement
and cost.

## Jewel mixes

Route `edit-config-grid/…JewelMix/`

The jewel stacking (mix/unmix) definitions.

## Plugins, chat commands, map editor

The lower part of the drop-down leads to [Plugins](plugins.md),
[Chat commands](chat-commands.md) and the [Map editor](map-editor.md).

## Full configuration

Route `edit-config/…GameConfiguration/`

The complete game configuration as one editable tree, including all collections
which the *General* page hides. Everything that has no dedicated page can be
reached from here — item options, item sets, quests, attributes, magic effects,
crafting definitions, and so on.

## The generic edit pages

Most configuration pages are generated automatically from the data model by
reflection. There are two of them:

### The grid (`edit-config-grid/{type}`)

A sortable, searchable and paged list of all objects of one type, with these
actions per row:

* **Edit** — open the object in the form
* **Duplicate** — create a copy, which is the fastest way to add a variant of an
  existing monster or item
* **Delete** — remove the object

…and an **Add new** button at the bottom.

### The form (`edit-config/{type}/{id}`)

A form with one input per property of the object, grouped by category. Referenced
objects are shown as drop-downs, collections as editable sub-lists which lead
deeper into the tree. The breadcrumb at the top is how you find your way back.

Some types have a specialized editor instead of (or in addition to) the generic
form — items, item storages and maps.

:::warning[It is a direct view of the data model]
The generic pages are a technical view of the data. They do not know the game
rules, so it is possible to create inconsistent or invalid configurations with
them. Some fields also can't be edited or created yet, because not every type has
a corresponding component.

Change one thing at a time and test it, and take a database backup before larger
edits.
:::

## Configuration search

The search box in the navigation area searches the whole configuration by name
and jumps directly to the edit page of a result. It is usually much faster than
walking the tree — if you know an item, monster or skill by name, search for it.

## Monster detection and ground skills

On an existing Season 6 installation, enable **Area Skill Hits Player** in
**Game configuration → General**, or apply the **Enable PvP area skills**
configuration update. This allows Aqua Beam, Flame, Twister (Tornado), Evil
Spirit, and other area skills to hit eligible players. PvP server settings and
safe zones still apply. Fresh Season 6 configurations enable this option.

A monster's `ViewRange` limits acquisition of new targets, including player summons. Seeing a player in the observation list does not extend detection beyond that range. Existing target retention uses the same configured range; no global aggro distance override is needed.

For area skills with `UseTargetAreaFilter`, distance-dependent hit chance is measured from the aimed ground tile to the victim. For other area skills it remains measured from the caster. This prevents an accurately aimed Flame from losing almost all of its hits merely because the caster is several tiles away. The area diameter, hit count, hit delay, and damage formulas remain configurable.

These corrections require deploying the updated game-server binaries and restarting the game server. They do not require a database configuration update, and updating only the client does not apply them.

## Guild admission and trading

Guild Masters and Assistant Guild Masters can receive and accept membership
requests. Battle Masters and ordinary members cannot admit applicants. Both the
applicant and the receiving officer must be available when the request is accepted.

Trade requests resolve the target from the requesting player's view. A visible
player can receive a request without first moving to refresh the other player's
view. Busy, unavailable, and unseen targets remain ineligible.

## Player-cast support buff duration

All Season 6 player-cast support buffs, including their master versions, last
60 seconds. Buff strength, costs, and targeting restrictions remain unchanged.
Duration bonuses from energy, level, or master skills no longer extend them.
Instant healing, item effects, passive skills, and hostile debuffs keep their own
rules.

Fresh databases include these durations. On an existing database, apply the
optional **Set support buffs to one minute** configuration update, then restart
the game server. This update replaces customized support buff durations.

## Imperial Guardian (Gaion) party entry and zone progression

When any party member enters through Jerint, other available party members with
their own valid ticket automatically join that same run. Each entrant consumes
one ticket use; reusable cash-shop passes keep their normal behavior. A member
without a valid ticket, below the event's level requirement, dead, trading,
using an NPC window, or already in another event remains outside. Entry still
obeys capacity and the event's opening period.

On every event day, killing the last monster unlocks the remaining gates and
keeps the current zone's time limit running. Destroy the middle and last blocking
gates, then enter the portal. The next zone's standby countdown begins when the
first player finishes entering it; party members can follow without restarting
that countdown. The final zone still completes when its last monster dies.

`ZoneDuration` includes the fights, gates, and portal entry. `StandbyDuration`
controls the gathering time in subsequent zones. The legacy
`StartNextZoneWhenCleared` setting no longer causes automatic progression.
Zone portals use the event map's configured enter gates in gate-number order.

Deploy the updated server binaries to apply this to both PC and mobile clients.
No client packet change or database update is required.
