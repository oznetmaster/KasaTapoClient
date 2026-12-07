// Copyright © 2026 Neil Colvin.
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using System;

namespace KasaTapoClient;

/// <summary>
/// Indicates that a write was skipped because the hub reported the child offline or no longer listed it.
/// </summary>
public sealed class DeviceUnavailableException : InvalidOperationException
	{
	internal DeviceUnavailableException (string childDeviceId, string host)
		: base ($"The hub at '{host}' reports child device '{childDeviceId}' offline or no longer lists it.")
		{
		}
	}
