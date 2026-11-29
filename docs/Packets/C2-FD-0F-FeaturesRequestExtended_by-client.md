# C2 FD 0F - FeaturesRequestExtended (by client)

## Is sent when

The custom client asks which features are active. On character entry it can also request configured item names by appending the first item type to include as a two-byte little-endian cursor in Data.

## Causes the following actions on the server side

The server answers with the matching RequestId and, when requested, a page of item names.

## Structure

| Index | Length | Data Type | Value | Description |
|-------|--------|-----------|-------|-------------|
| 0 | 1 |   Byte   | 0xC2  | [Packet type](PacketTypes.md) |
| 1 | 2 |    Short   |      | Packet header - length of the packet |
| 3 | 1 |    Byte   | 0xFD  | Packet header - packet type identifier |
| 4 | 1 |    Byte   | 0x0F  | Packet header - sub packet type identifier |
| 5 | 1 | Byte |  | Operation |
| 6 | 4 | IntegerLittleEndian |  | RequestId |
| 10 |  | Binary |  | Data |