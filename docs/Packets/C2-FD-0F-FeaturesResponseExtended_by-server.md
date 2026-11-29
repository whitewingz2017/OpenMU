# C2 FD 0F - FeaturesResponseExtended (by server)

## Is sent when

A features request was processed.

## Causes the following actions on the client side

The client reads UTF-8 JSON with RequestId, Features and ItemAttributesRevision. If present, ItemNames holds Names keyed by item type and Next, the cursor for the next page or zero for the last page.

## Structure

| Index | Length | Data Type | Value | Description |
|-------|--------|-----------|-------|-------------|
| 0 | 1 |   Byte   | 0xC2  | [Packet type](PacketTypes.md) |
| 1 | 2 |    Short   |      | Packet header - length of the packet |
| 3 | 1 |    Byte   | 0xFD  | Packet header - packet type identifier |
| 4 | 1 |    Byte   | 0x0F  | Packet header - sub packet type identifier |
| 5 |  | Binary |  | Data |