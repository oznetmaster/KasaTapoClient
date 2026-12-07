# KasaTapoClient 2.3.0

- `ChildDevice.IsAvailable` reports whether a SMART hub lists a child as online or offline. A complete list that omits the child reports it unavailable. Missing or unrecognized availability information is represented as `null`.
- Writes to a child the hub has confirmed unavailable fail locally with `DeviceUnavailableException`. The exception derives from `InvalidOperationException`, so existing handlers for that type still apply. Writes can resume after the hub reports the child back online.
- A hub refresh skips optional detail requests for children already reported offline. Failed or incomplete child-list reads cannot confirm a removal.

The release targets .NET 10 and .NET Framework 4.7.2 and includes matching portable symbols. Regression tests use simulated SMART hub responses and cover offline writes, removal, recovery, unknown status and failed child-list reads.

[Upstream behavior reference](https://github.com/python-kasa/python-kasa/pull/1830).
