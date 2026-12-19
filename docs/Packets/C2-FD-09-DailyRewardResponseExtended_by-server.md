# C2 FD 09 - DailyRewardResponseExtended (by server)

## Is sent when

A player enters the game world with the daily login rewards enabled, or a daily reward request has been processed.

## Causes the following actions on the client side

The client displays UTF-8 JSON containing RequestId (zero when entering the world), Status, Enabled, Month (year times 100 plus month), Today, DaysInMonth, ClaimedMask (bit 0 is day 1) and Days (Day, Zen, WCoinC, WCoinP, GoblinPoints and an optional Item with ItemType, Name, Level, Durability, Luck, Skill, Option and Excellent). It opens the calendar by itself when today's reward can be claimed.

## Structure

| Index | Length | Data Type | Value | Description |
|-------|--------|-----------|-------|-------------|
| 0 | 1 |   Byte   | 0xC2  | [Packet type](PacketTypes.md) |
| 1 | 2 |    Short   |      | Packet header - length of the packet |
| 3 | 1 |    Byte   | 0xFD  | Packet header - packet type identifier |
| 4 | 1 |    Byte   | 0x09  | Packet header - sub packet type identifier |
| 5 |  | Binary |  | Data |