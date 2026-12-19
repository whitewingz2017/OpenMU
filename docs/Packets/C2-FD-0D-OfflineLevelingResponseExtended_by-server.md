# C2 FD 0D - OfflineLevelingResponseExtended (by server)

## Is sent when

An offline leveling request was processed, or the /offlevel command asks the client to open the window (RequestId zero, Open).

## Causes the following actions on the client side

The client displays UTF-8 JSON with RequestId, Result, Open, the allowed Currencies (Currency, PerHour, Balance, ProtectionCurrency, ProtectionPerHour, ProtectionBalance), AllowProtection, MaximumHours, LevelBasedZen, ZenStart and ZenByHours.

## Structure

| Index | Length | Data Type | Value | Description |
|-------|--------|-----------|-------|-------------|
| 0 | 1 |   Byte   | 0xC2  | [Packet type](PacketTypes.md) |
| 1 | 2 |    Short   |      | Packet header - length of the packet |
| 3 | 1 |    Byte   | 0xFD  | Packet header - packet type identifier |
| 4 | 1 |    Byte   | 0x0D  | Packet header - sub packet type identifier |
| 5 |  | Binary |  | Data |