---
title: Daily login rewards
sidebar_label: Daily login rewards
description: A calendar month of rewards which every account claims once per day in the custom client.
---

# Daily login rewards

Every day of the month has its own reward. An account claims the reward of the
current day once, in the custom client's **Daily Rewards** window. Original
Season 6 clients don't have this window.

## How it works

- Day *N* of the month grants the reward configured for day *N*.
- Only the current day can be claimed. A day that passes unclaimed is lost.
- The claimed days start over on the first day of each month.
- Rewards are tracked per account: when one character claims the day's reward,
  the account's other characters can't claim it again that day.
- Days follow the server's local time. A new day starts at the server's midnight.
- The same day can offer rewards to different class families. On a choice day,
  the player selects one standalone item or one named package. A package counts
  as one choice and grants all its items together. Characters see a package
  only when they can receive every piece. A sole eligible reward can be claimed
  directly.
- Configured currency is available to every class. Zen and items go to the
  claiming character, while coins go to the account. A currency-only claim
  still uses the account's claim for that day.
- If the granted items cannot fit into the inventory or the Zen would exceed
  the carry limit, nothing is granted and the day stays claimable.

The window opens by itself once after a character enters the game from character
selection, if today's reward is still unclaimed. Players can open it again from
**DAILY** in the top-right button row (modern theme) or **Daily Rewards** in the
window menu.
Today's card is gold, claimed days are green and missed days are red.
Select any day to preview its rewards. Only today's card offers the claim action.

## Configuration

The feature is disabled by default. In the admin panel, open
**Configuration > Daily Login Rewards**:

1. Click **Activate**.
2. The page shows the month as a calendar of 31 slots. Green slots have a
   reward and list it; red slots are empty.
3. Click a day and set its Zen, WCoinC, WCoinP and Goblin Points. Use **Add item**
   for each item, searching by name or `group:number`. Click an item in the list
   to edit its level, stack quantity, skill, luck and options. A skin can be
   assigned one of its allowed bonuses.
4. Leave **Class family** on **Automatic** to use the item's configured
   classes across their full promotion chains. Select a family to narrow an
   item to that family. For example, on day 3 assign Silk Helm to Elf and
   Dragon Helm to Dark Knight. Muse Elf and High Elf see Silk Helm. Blade
   Knight and Blade Master see Dragon Helm.
5. Set **Item duration (hours)** for each item. Enter `24` for one day or `0`
   for permanent. The timer starts on claim and continues offline. Timed items
   require the **Item expiration** plugin.
6. Click **Add package**, enter its name, and optionally select its **Package
   class family**. The item picker shows items eligible for that family, and new
   items added inside that package inherit its family. Pick the first item,
   then use **Add item** inside the package to add the other pieces. For example,
   add **Agi Elf** with a bow and armor set, and **Energy Elf (Buffer)** with
   a mace, shield and armor set. Set both packages to **Elf**. The player sees
   both options and claims all the pieces in the package they choose.
   **Add package** turns on **Let the player
   choose one item or package**. Add another package or use **Add standalone
   item** for a standalone choice. A class can see up to eight choices,
   with up to 15 items in each named package. The editor accepts up to 56 item
   entries per day. With choice disabled, the day grants one bundle of up to
   eight eligible items per class.
7. Click **Save changes**. **Clear day** removes all rewards from that day.
   **Discard changes** reloads the saved rewards.

Multi-item days require a client with support for daily reward offers. Update
Windows and Android clients before publishing packages with more than eight
items so players can open the calendar and claim those packages.

A red slot has no reward. Days 29 to 31 only appear in months which have
them.

The claimed days are stored with the account. Existing servers need the
`DailyLoginRewards` database migration, which the server applies on start when
automatic schema updates are enabled.
