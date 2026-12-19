# C2 FD 0E - ItemBonusesResponseExtended (by server)

## Is sent when

An item attributes request was processed.

## Causes the following actions on the client side

The client adds the lines in purple to the items' tooltips: UTF-8 JSON with RequestId and Items, each with its Type (group * 512 + number) and Lines (Text, and ByLevel with the text of item levels which have a level bonus).

## Structure

| Index | Length | Data Type | Value | Description |
|-------|--------|-----------|-------|-------------|
| 0 | 1 |   Byte   | 0xC2  | [Packet type](PacketTypes.md) |
| 1 | 2 |    Short   |      | Packet header - length of the packet |
| 3 | 1 |    Byte   | 0xFD  | Packet header - packet type identifier |
| 4 | 1 |    Byte   | 0x0E  | Packet header - sub packet type identifier |
| 5 |  | Binary |  | Data |