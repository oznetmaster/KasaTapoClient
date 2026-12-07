// Copyright © 2026 Neil Colvin.
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

using System;
using System.IO;
using System.Threading.Tasks;

using KasaTapoClient;

using NUnit.Framework;

namespace KasaClient.Tests;

[TestFixture]
public sealed class HubChildAvailabilityTests
	{
	private const string CHILD = """{"device_id":"child","category":"subg.trigger.button","report_interval":60,"double_click_info":{"enable":true}}""";
	private const string ONLINE = """{"device_id":"child","status":"online","report_interval":60}""";
	private const string OFFLINE = """{"device_id":"child","status":"OFFLINE","report_interval":60}""";
	private const string SUCCESS = """{"error_code":0}""";

	[Test]
	public async Task OfflineChild_RejectsAllWritesWithoutContactingChild_AndRecoversOnRefresh ()
		{
		var transport = new FakeDeviceTransport (sendResponses:
			[
			HubResponse (OFFLINE, childComponents: """{"device_id":"child","component_list":[{"id":"double_click","ver_code":1}]}"""),
			HubResponse (ONLINE),
			SUCCESS,
			HubResponse (ONLINE),
			]);
		using var hub = CreateHub (transport);
		await hub.UpdateAsync ();
		ChildDevice child = hub.GetChildDevice ("child")!;
		Assert.That (child.IsAvailable, Is.False);
		Assert.That (child.Info, Is.Not.Null);
		await Assert.ThatAsync (() => child.TurnOnAsync (), Throws.TypeOf<DeviceUnavailableException> ());
		await Assert.ThatAsync (() => child.TurnOffAsync (), Throws.TypeOf<DeviceUnavailableException> ());
		await Assert.ThatAsync (() => child.SetDoubleClickEnabledAsync (false), Throws.TypeOf<DeviceUnavailableException> ());
		await Assert.ThatAsync (() => child.SetReportIntervalAsync (45), Throws.TypeOf<DeviceUnavailableException> ());
		Assert.That (transport.SentCommands, Has.Count.EqualTo (1));

		await child.UpdateAsync ();
		Assert.That (child.IsAvailable, Is.True);
		await child.SetReportIntervalAsync (45);
		Assert.That (transport.SentCommands, Has.Count.EqualTo (4));
		Assert.That (transport.SentCommands[2], Does.Contain ("\"control_child\"").And.Contain ("\"report_interval\":45"));
		}

	[Test]
	public async Task DelistedChild_PreexistingHandleTracksRemovalAndReappearance ()
		{
		var transport = new FakeDeviceTransport (sendResponses:
			[HubResponse (ONLINE), HubResponse ("", sum: 0), HubResponse (ONLINE), SUCCESS, HubResponse (ONLINE)]);
		using var hub = CreateHub (transport);
		await hub.UpdateAsync ();
		ChildDevice child = hub.GetChildDevice ("child")!;

		await hub.UpdateAsync ();
		Assert.That (child.Info, Is.Null);
		Assert.That (child.IsAvailable, Is.False);
		await Assert.ThatAsync (() => child.SetReportIntervalAsync (45), Throws.TypeOf<DeviceUnavailableException> ());
		Assert.That (transport.SentCommands, Has.Count.EqualTo (2));

		await hub.UpdateAsync ();
		Assert.That (child.IsAvailable, Is.True);
		await child.SetReportIntervalAsync (45);
		Assert.That (transport.SentCommands, Has.Count.EqualTo (5));
		}

	[TestCase (CHILD)]
	[TestCase ("""{"device_id":"child","status":"unrecognized","report_interval":60}""")]
	public async Task ListedChildWithoutKnownStatus_AllowsWrite (string childJson)
		{
		var transport = new FakeDeviceTransport (sendResponses: [HubResponse (childJson), SUCCESS, HubResponse (childJson)]);
		using var hub = CreateHub (transport);
		await hub.UpdateAsync ();
		ChildDevice child = hub.GetChildDevice ("child")!;
		Assert.That (child.IsAvailable, Is.Null);
		await child.SetReportIntervalAsync (45);
		Assert.That (transport.SentCommands, Has.Count.EqualTo (3));
		}

	[Test]
	public async Task FailedChildListResult_DoesNotConfirmRemoval ()
		{
		var transport = new FakeDeviceTransport (sendResponses: [HubResponse (ONLINE), HubResponse ("", sum: 0, childListError: -1002)]);
		using var hub = CreateHub (transport);
		await hub.UpdateAsync ();
		ChildDevice child = hub.GetChildDevice ("child")!;
		await hub.UpdateAsync ();

		Assert.That (child.IsAvailable, Is.Null);
		await Assert.ThatAsync (() => child.SetReportIntervalAsync (45), Throws.TypeOf<InvalidOperationException> ());
		Assert.That (transport.SentCommands, Has.Count.EqualTo (2));
		}

	[Test]
	public async Task FailedChildListPage_PreservesLastSuccessfulAvailability ()
		{
		var transport = new FakeDeviceTransport (sendResponses:
			[
			HubResponse (ONLINE),
			HubResponse ("""{"device_id":"other"}""", sum: 2),
			"""{"error_code":-1002,"result":{"sum":2,"start_index":1,"child_device_list":[{"device_id":"other-2"}]}}""",
			]);
		using var hub = CreateHub (transport);
		await hub.UpdateAsync ();
		ChildDevice child = hub.GetChildDevice ("child")!;
		await Assert.ThatAsync (() => hub.UpdateAsync (), Throws.TypeOf<InvalidDataException> ());

		Assert.That (child.IsAvailable, Is.True);
		Assert.That (child.Info, Is.Not.Null);
		}

	private static KasaDevice CreateHub (FakeDeviceTransport transport) => new (
		new DeviceConfiguration ("127.0.0.1", connectionOptions: new DeviceConnectionOptions (
			connectionParameters: new DeviceConnectionParameters (DeviceFamilyKind.SmartTapoHub, DeviceEncryptionKind.Aes))), transport);

	private static string HubResponse (string children, string childComponents = "", int sum = 1, int childListError = 0) =>
		$$$"""
		{"error_code":0,"result":{"responses":[
			{"method":"get_device_info","error_code":0,"result":{"model":"H100","type":"SMART.TAPOHUB","device_id":"hub"}},
			{"method":"component_nego","error_code":0,"result":{"component_list":[{"id":"child_device","ver_code":1}]}},
			{"method":"get_child_device_list","error_code":{{{childListError}}},"result":{"sum":{{{sum}}},"start_index":0,"child_device_list":[{{{children}}}]}},
			{"method":"get_child_device_component_list","error_code":0,"result":{"child_component_list":[{{{childComponents}}}]}}
		]}}
		""";
	}
