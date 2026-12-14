// Copyright © 2026 Neil Colvin.
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// Protocol reference: python-kasa 0.13.0, TemperatureRecords.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;

using KasaTapoClient.Internal;

namespace KasaTapoClient;

/// <summary>Temperature samples stored by a thermostat for the preceding 24 hours.</summary>
public sealed class ChildTemperatureHistory
	{
	internal ChildTemperatureHistory (int?[] records, string? unit)
		{
		Temperatures = Array.AsReadOnly (Array.ConvertAll<int?, double?> (records,
			static record => record is null or -1000 ? null : record.Value / 10d));
		Unit = unit;
		}

	/// <summary>Gets the interval between adjacent samples.</summary>
	/// <value>Fifteen minutes.</value>
	public static TimeSpan SampleInterval { get; } = TimeSpan.FromMinutes (15);

	/// <summary>Gets the samples from oldest to newest, with null for each missing reading.</summary>
	/// <value>Temperature readings in the device's reported scale, with missing sample positions preserved.</value>
	public IReadOnlyList<double?> Temperatures { get; }

	/// <summary>Gets the temperature unit last reported by the thermostat.</summary>
	/// <value>The device's reported unit, or null if it was not available.</value>
	public string? Unit { get; }
	}

public sealed partial class KasaDevice
	{
	private const string TEMPERATURE_RECORD_COMPONENT = "temp_record";
	private const string TEMPERATURE_RECORD_METHOD = "get_temperature_records";

	internal static bool HasChildTemperatureHistory (ChildDeviceInfo? child) =>
		child?.ComponentIds.Contains (TEMPERATURE_RECORD_COMPONENT, StringComparer.OrdinalIgnoreCase) == true;

	internal Task<ChildTemperatureHistory> ReadChildTemperatureHistoryAsync (string childId, CancellationToken cancellationToken) =>
		RunDeviceOperationAsync (async token =>
			{
			if (GetChildAvailability (childId) == false)
				throw new DeviceUnavailableException (childId, Host);

			if (!HasChildTemperatureHistory (GetChild (childId)))
				throw new NotSupportedException ("The child device does not advertise temperature records.");

			string? unit = GetChildState (childId)?.TemperatureUnit;
			string raw = await ExecuteCommandCoreAsync (
				KasaCommands.CreateSmartChildRequest (childId, TEMPERATURE_RECORD_METHOD), token).ConfigureAwait (false);
			var hub = WireJson.Read<ResponseEnvelope<ChildControlResultDto<TemperatureRecordsDto>>> (raw);
			var child = hub.Result?.ResponseData;
			if (hub.ErrorCode is not (null or 0) || child?.ErrorCode is not (null or 0) || child?.Result is not { } records)
				throw new InvalidDataException ("The hub did not return a successful child temperature history response.");

			return new ChildTemperatureHistory (records.Temperatures ?? [], unit);
			}, cancellationToken);

	private sealed class TemperatureRecordsDto
		{
		[JsonPropertyName ("temp_data")]
		public int?[]? Temperatures { get; set; }
		}
	}
