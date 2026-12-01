---
title: Item drops
sidebar_position: 7.5
description: Configure all item drops on one page — drop groups of maps, monsters and boxes, and the drop chances per monster.
---

# Item drops

**Navigation:** *Configuration → Item drops* — route `/edit-item-drops`

Drops are spread over many places of the configuration: drop item groups on maps
and monsters, the drops of boxes on the item definitions, the drop levels of the
items, the option chances and a few general settings. This page brings all of
them together, so you don't have to walk through the
[generic edit pages](game-configuration.md#the-generic-edit-pages).

Each part of the page is a section which can be expanded and collapsed. The
search box at the top filters all sections at once — by the name of a map,
monster, item or drop group. **Save changes** and **Discard changes** are at the
top and at the bottom of the page; if you try to leave the page with unsaved
changes, you are asked to confirm.

The **Separate Excellent accessory drops** plugin's configuration button opens
this page filtered to `ExcellentAccessories`. Set each ring/pendant group's
**Chance (%)** here; 1 means 1%, and 0 disables its drops. The equipment groups
have independent chances. These chances participate in the normal drop roll
described below, including proportional scaling when their total exceeds 100%.

:::warning[Changes need a reload]
Like all configuration data, the drops are loaded when a game server starts.
After saving, use **Reload configuration and restart all game servers** on the
[Servers page](servers.md).
:::

## How drops are determined

When a monster is killed, the server collects the drop item groups which apply
to it:

* the groups of the **monster** itself,
* the groups of the **map** it was killed on, but only those whose monster level
  range includes the level of the monster, and whose *only for monster*
  restriction (if set) matches,
* the groups of active **quests** of the killer (or the party).

Destructible objects only use their own groups.

A monster then rolls up to its **maximum item drops** times:

1. Groups with a chance of **100 %** drop always; each of them uses up one roll.
2. For the remaining rolls, **one** of the other groups is selected by its
   chance. The chances are added up: with 50 % money, 30 % random items and
   0.01 % excellent items, a roll results in money half of the time, and in
   nothing 19.99 % of the time. If the chances add up to more than 100 %, they
   are scaled down proportionally, and there is no chance of dropping nothing.

What exactly drops for a selected group depends on its *possible items* and its
*type*: if the group has possible items, one of them drops. Otherwise, it's a
random item which fits to the monster level, a random excellent or ancient item,
or money. With the **Level-based monster Zen** plugin active, the total money for
a kill is `Base Zen + monster level × Zen per monster level + random(0, Maximum random Zen)`.
The random upper bound is inclusive. Defaults are 200 base, 75 per monster level,
and up to 100 random Zen: Budge Dragons (level 4) give 500–600, Elite Yetis
(level 36) give 2,900–3,000, and level-100 monsters give 7,700–7,800 before bonuses.
This is a test balance curve calibrated to those low-level reference amounts,
not a reproduction of another server's formula. Higher monsters scale linearly.
The amount is independent of character level, EXP rates and party size. Existing
drop chances still apply.

Adjust these three values in the plugin's custom configuration in the admin panel.
The amount is calculated before either ground drops or direct payouts. Parties
share it in proportion to their calculated EXP, and each recipient's own Zen
bonus applies at payout. Boxes and fixed money rewards are unaffected. Disabling
the plugin restores the original calculated EXP plus 7 formula.

## Sections

### General settings

The settings of the game configuration which affect all drops:

| Setting | Meaning |
|---|---|
| Drop money | Whether monsters drop money on the ground, or add it to the inventory of the killer directly |
| Item drop duration | How many seconds a dropped item stays on the ground |
| Maximum item option level | The highest item option level (+4, +8, +12, +16) a dropped item can get |
| Excellent item drop level delta | How many levels a monster must be above the drop level of an item, so that it can drop as excellent item |

### Drop chance overview per monster

A read-only overview which shows, for each map, the monsters which spawn there
(taken from the monster spawn areas), and which drop groups apply to them,
following the rules [above](#how-drops-are-determined):

| Column | Meaning |
|---|---|
| Level | The level of the monster, which decides which map groups apply |
| Maximum item drops | How many rolls the monster has |
| Drop item groups | The number of groups which apply — hover over it to see their names and chances |
| Guaranteed drops | The number of groups with a chance of 100 % |
| Total chance | The sum of the chances of all other groups, per roll. It's shown in red when it exceeds 100 %. |
| No drop | The chance that a roll results in nothing |

Quest item drops are not included, because they depend on the player.

![Drop chance overview per monster](/img/admin-panel/drop-chance-overview.png)

### Map drop groups

The drop groups which apply to the monsters of the maps they are assigned to,
including the common money, random item and excellent item groups.

Each group is one row, where you can edit:

| Field | Meaning |
|---|---|
| Description | The name of the group |
| Type | What drops: `Money`, `RandomItem`, `Excellent`, `Ancient`, `SocketItem`, `Jewel`, or `None` for one of the possible items |
| Chance (%) | The chance of the group to be selected in a roll, from 0 to 100 % |
| Item level | The level of the dropped item. When empty, random items get a level which fits to the monster level, and the possible items drop at +0. |
| Min./Max. monster level | The level range of monsters this group applies to. Empty means no limit. |

The possible items are listed in a second row below each group. The ▾ button
opens the details, where you can select the **possible items**, the **assigned
maps** (with buttons to assign the group to all maps or remove it from all maps),
and restrict the group to a single monster (**only for monster**). If no items
are selected, random items are dropped depending on the type and the monster
level. The possible items of a map group are additionally filtered by the
monster level, so that e.g. a high level item doesn't drop from a low level
monster.

A group which isn't assigned to any map doesn't drop anywhere.
**Add drop item group** creates a new one, the 🗑 button deletes a group.

### Monster drops

The drop groups of specific monsters — for example bosses or golden monsters.
Each monster is shown with its **maximum item drops** and its groups, which are
edited like the [map drop groups](#map-drop-groups). They apply in addition to the
map drop groups.

To add drops to a monster which has none yet, select it at the bottom of the
section and click **Add drop item group**. Removing a group from a monster
deletes the group, if nothing else uses it.

![Monster drops](/img/admin-panel/monster-drops.png)

### Quest and event drop groups

Drop groups which are used by quest item requirements or as mini game rewards.
The *Used by* column shows where. They can be edited here, but not deleted, as
long as they are used.

### Separate Excellent accessory chances

Season Six common monster drops use two independent types: **ExcellentEquipment** excludes rings and
pendants, while **ExcellentAccessories** selects rings and pendants which support Excellent options.
Their **Chance (%)** values start equal to the previous common Excellent chance (0.01% in fresh
default data). Change the accessory row to lower or raise only the accessory chance. Both groups use
the usual item and monster drop-level restrictions. A category with no eligible items does not fall
back to the other category.

On an existing server, apply **Separate Excellent accessory drops** under Configuration Updates,
then restart the rebuilt server. This preserves your equipment chance and starts the accessory
chance at the same value. The update preserves explicit item lists and item-box groups, and
repeating it preserves later rate edits.

The categories have separate intervals in the existing weighted drop selection. When all chance
groups total less than 100%, the category chances add when both categories have eligible items:
equal 0.01% category chances give a combined 0.02% Excellent chance before player drop-rate
modifiers. Above 100%, the existing normalization applies. The original **Excellent** type remains
available for unrestricted drops and existing item boxes.

### Item box drops

Firecracker, Heart of Love, Silver Medal, Gold Medal and Box of Heaven appear
under their own names. Season Six stores these as Box of Luck (item 14:11)
at source levels +2, +3, +5, +6 and +7 respectively. These source levels select
the box; the separate **Min./Max. item level** fields control the reward's +level.
The standalone Firecracker (14:63, +0) also supports rewards and retains its fireworks.

Expand a reward group's details to choose **Reward Luck**, **Reward skill**,
**Normal option level** (0–7), and **Excellent options**. Item defaults preserve
the existing random option rules. Choose Yes or No to force Luck or skill;
choose exact Excellent options and select the desired flags, or select none
to remove Excellent options. These settings affect only that reward group.
Unsupported options are skipped and normal option levels are capped to the
reward item's supported values. Fixed pet options are retained.
For different settings per item, create separate groups with one possible item each.
Use the group chances to mix normal and Excellent rewards.

Existing servers need the schema update from Setup after installing the rebuilt
server and admin panel. The optional **Configurable event reward boxes** update
gives a fireworks-only standalone Firecracker the existing Box of Luck +2
reward tables, including its zen fallback. Customized Firecracker rewards are
preserved. Restart the server after applying and editing the reward tables.

What drops when a player drops an item like a *Box of Luck* or a
*Box of Kundun*. For each such item, one of its groups with the matching
**source item level** is selected by its chance. If those chances add up to more
than 100%, they are scaled proportionally so every group with a positive chance
can still roll. A money group set to 100% pays Zen when the other groups miss.
For a normal item group, the box picks one item from its **Possible items**
list at equal odds. In addition to the fields of the map drop groups, a group
has:

| Field | Meaning |
|---|---|
| Source item level | The level of the box this group applies to, e.g. *Box of Kundun +3* |
| Min./Max. item level | The level range of the dropped item |
| Money amount | The amount of money, for groups of type `Money` |
| Required character level | The minimum level of the character who drops the box. If the character is below the required level of any of the matching groups, the box can't be dropped at all. |
| Drop effect | The effect which is shown in the game client, e.g. fireworks |

![Item box drops](/img/admin-panel/item-box-drops.png)

To add drops to an item which has none yet, select it at the bottom of the
section and click **Add drop item group**.

### Randomly dropped items

Which items can drop as random items (by the groups of type `RandomItem`,
`Excellent` and so on), and at which monster levels:

| Field | Meaning |
|---|---|
| Drops from monsters | Whether the item is dropped randomly at all |
| Drop level | The minimum monster level at which the item drops |
| Maximum drop level | The maximum monster level at which the item drops. Empty means no limit. |

Use *Show only items which drop from monsters* to hide all others.

### Item option chances

The chances that options are added to a dropped item — luck, the normal item
option and the excellent options:

| Field | Meaning |
|---|---|
| Adds randomly | Whether the option is added randomly to dropped items at all. Excellent options are only added to excellent items. |
| Add chance (%) | The chance that the option is added |
| Maximum options per item | For options with several possibilities, like the excellent options: how many of them an item can get at most |
