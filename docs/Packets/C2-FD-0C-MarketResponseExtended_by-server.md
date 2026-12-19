# C2 FD 0C - MarketResponseExtended (by server)

## Is sent when

A Marketplace request was processed.

## Causes the following actions on the client side

The client displays UTF-8 JSON with RequestId, Result, the settings (currencies with their tax, listing limits), the requested page of listings, the player's own listings and history, each with the item data in the inventory format.

## Structure

| Index | Length | Data Type | Value | Description |
|-------|--------|-----------|-------|-------------|
| 0 | 1 |   Byte   | 0xC2  | [Packet type](PacketTypes.md) |
| 1 | 2 |    Short   |      | Packet header - length of the packet |
| 3 | 1 |    Byte   | 0xFD  | Packet header - packet type identifier |
| 4 | 1 |    Byte   | 0x0C  | Packet header - sub packet type identifier |
| 5 |  | Binary |  | Data |