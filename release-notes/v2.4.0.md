# KasaTapoClient 2.4.0

The KE100 radiator thermostat valve exposes temperature history through its SMART hub when the child advertises `temp_record`. Check `child.Thermostat.SupportsTemperatureHistory` and call `GetTemperatureHistoryAsync` when that capability is available. The typed result preserves 15-minute sample positions and missing readings. Ordinary refreshes do not request history.

This release targets .NET 10 and .NET Framework 4.7.2, updates the .NET Framework System.Text.Json dependency to 10.0.16 and includes matching portable symbols. The KE100 regressions use simulated protocol responses. The T310 and T315 report the separate `temp_humidity_record` capability.

189 offline tests passed per framework and configuration in Debug and Release. Nine focused regressions passed on Crestron processor Mono. [Validation record](https://github.com/oznetmaster/KasaTapoClient/blob/v2.4.0/release-validation/v2.4.0.json)
