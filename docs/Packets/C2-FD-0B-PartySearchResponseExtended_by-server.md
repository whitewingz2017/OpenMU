# C2 FD 0B - PartySearchResponseExtended (by server)

## Is sent when

A Party Search request was processed.

## Causes the following actions on the client side

The client displays UTF-8 JSON with RequestId, Result, Settings (the player's own listing, or null) and Parties (Leader, Map, X, Y, Level, MinimumLevel, Members, MaxMembers, Classes, GuildOnly, SameGuild, Password, Joinable).

## Structure

| Index | Length | Data Type | Value | Description |
|-------|--------|-----------|-------|-------------|
| 0 | 1 |   Byte   | 0xC2  | [Packet type](PacketTypes.md) |
| 1 | 2 |    Short   |      | Packet header - length of the packet |
| 3 | 1 |    Byte   | 0xFD  | Packet header - packet type identifier |
| 4 | 1 |    Byte   | 0x0B  | Packet header - sub packet type identifier |
| 5 |  | Binary |  | Data |