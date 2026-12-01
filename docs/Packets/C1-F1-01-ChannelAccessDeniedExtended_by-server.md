# C1 F1 01 - ChannelAccessDeniedExtended (by server)

## Is sent when

An authenticated account does not meet the selected channel's access requirements.

## Causes the following actions on the client side

Shows the reason for the login denial. Clients without support for the extra byte display the standard login result.

## Structure

| Index | Length | Data Type | Value | Description |
|-------|--------|-----------|-------|-------------|
| 0 | 1 |   Byte   | 0xC1  | [Packet type](PacketTypes.md) |
| 1 | 1 |    Byte   |   6   | Packet header - length of the packet |
| 2 | 1 |    Byte   | 0xF1  | Packet header - packet type identifier |
| 3 | 1 |    Byte   | 0x01  | Packet header - sub packet type identifier |
| 4 | 1 | Byte |  | LegacyResult |
| 5 | 1 | AccessDenialReason |  | Reason |

### AccessDenialReason Enum

The reason the account may not enter the channel.

| Value | Name | Description |
|-------|------|-------------|
| 1 | ChannelAccessDenied | The account cannot enter the restricted channel. |
| 2 | VipRequired | The account does not have active Gold Channel time. |