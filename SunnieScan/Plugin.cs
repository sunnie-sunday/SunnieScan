// SPDX-License-Identifier: GPL-3.0-or-later
// SPDX-FileCopyrightText: 2026 https://echo-unvaulted.net
// SPDX-FileType: SOURCE
// SPDX-FileContributor: Contributions by /xivg/

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text.Json;
using Dalamud.Game.ClientState.Objects.Enums;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.IoC;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game.Character;
using NativeCharacter = FFXIVClientStructs.FFXIV.Client.Game.Character.Character;

namespace SunnieScan;

public sealed class Plugin : IDalamudPlugin
{
	private static readonly TimeSpan ScanInterval = TimeSpan.FromSeconds(10);

	[PluginService] private static IFramework Framework { get; set; } = null!;
	[PluginService] private static IObjectTable ObjectTable { get; set; } = null!;
	[PluginService] private static IClientState ClientState { get; set; } = null!;
	[PluginService] private static IChatGui ChatGui { get; set; } = null!;
	[PluginService] private static IPluginLog Log { get; set; } = null!;
	[PluginService] private static IDalamudPluginInterface PluginInterface { get; set; } = null!;

	private readonly HashSet<ulong> scannedIds;
	private TimeSpan timeSinceLastScan = TimeSpan.Zero;

	public Plugin()
	{
		var scannedIdsPath = Path.Combine(PluginInterface.GetPluginConfigDirectory(), "cache.json");
		scannedIds = new HashSet<ulong>(TryLoadJson<List<ulong>>(scannedIdsPath)
			?? new List<ulong>());

		Framework.Update += OnFrameworkUpdate;
	}

	private static readonly JsonSerializerOptions IndentedJson = new()
	{
		WriteIndented = true,
		IndentCharacter = '\t',
		IndentSize = 1
	};

	private void OnFrameworkUpdate(IFramework framework)
	{
		timeSinceLastScan += framework.UpdateDelta;
		if (timeSinceLastScan < ScanInterval)
			return;

		timeSinceLastScan = TimeSpan.Zero;
		Scan();
	}

	private void Scan()
	{
		var player = ObjectTable.LocalPlayer;
		if (player == null)
			return;

		var territoryId = ClientState.TerritoryType;
		var worldId = player.CurrentWorld.RowId;
		var playerPosition = player.Position;

		var configDir = PluginInterface.GetPluginConfigDirectory();
		var outputPath = Path.Combine(configDir, "pcs.json");
		var scannedIdsPath = Path.Combine(configDir, "cache.json");

		var pcs = ObjectTable
			.Where(o => o.IsValid()
				&& o.ObjectKind == ObjectKind.Pc
				&& !string.IsNullOrEmpty(o.Name.TextValue))
			.Select(o => BuildPcEntry((ICharacter)o, territoryId, worldId, playerPosition))
			.Where(pc => pc.ContentId != 0 && !scannedIds.Contains(pc.ContentId))
			.ToList();

		if (pcs.Count == 0)
			return;

		Directory.CreateDirectory(configDir);

		var byId = new Dictionary<ulong, PcEntry>();
		foreach (var entry in TryLoadJson<List<PcEntry>>(outputPath) ?? new List<PcEntry>())
			byId[entry.ContentId] = entry;

		var newCount = 0;
		foreach (var pc in pcs)
		{
			if (!scannedIds.Add(pc.ContentId))
				continue;
			byId[pc.ContentId] = pc;
			newCount++;
		}

		var combined = byId.Values.OrderBy(n => n.Distance).ToList();

		var scannedIdsList = scannedIds.OrderBy(id => id).ToList();
		WriteFileAtomic(outputPath, JsonSerializer.Serialize(combined, IndentedJson));
		WriteFileAtomic(scannedIdsPath, JsonSerializer.Serialize(scannedIdsList, IndentedJson));

		var dalamudRoot = Directory.GetParent(configDir)?.Parent?.FullName;
		var displayPath = dalamudRoot != null
			? Path.GetRelativePath(dalamudRoot, outputPath)
			: outputPath;

		var summary = $"[SunnieScan] Added {newCount} new PCs ({combined.Count} total, "
			+ $"{scannedIds.Count} unique IDs) to {displayPath}";
		Log.Information(summary);
		ChatGui.Print(summary);
	}

	private static T? TryLoadJson<T>(string path) where T : class
	{
		if (!File.Exists(path))
			return null;

		try
		{
			return JsonSerializer.Deserialize<T>(File.ReadAllText(path));
		}
		catch (JsonException ex)
		{
			var timestamp = DateTime.UtcNow.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture);
			var backupPath = $"{path}.{timestamp}.corrupt";
			File.Move(path, backupPath);
			Log.Warning($"[SunnieScan] Failed to parse existing {path}, moved to {backupPath}: {ex.Message}");
			return null;
		}
	}

	private static void WriteFileAtomic(string path, string contents)
	{
		var tempPath = $"{path}.{Environment.ProcessId}.tmp";
		File.WriteAllText(tempPath, contents);
		File.Move(tempPath, path, overwrite: true);
	}

	public void Dispose()
	{
		Framework.Update -= OnFrameworkUpdate;
	}

	private static unsafe PcEntry BuildPcEntry(
		ICharacter character, uint territoryId, uint worldId, Vector3 playerPosition)
	{
		var native = (NativeCharacter*)character.Address;
		var homeWorld = native->HomeWorld;
		var contentId = native->ContentId;
		var titleId = native->TitleId;
		var position = character.Position;

		var equipment = new Dictionary<string, EquipmentItem>();
		var equipSlots = native->DrawData.EquipmentModelIds;
		for (var i = 0; i < EquipmentSlotNames.Length && i < equipSlots.Length; i++)
		{
			var slot = equipSlots[i];
			equipment[EquipmentSlotNames[i]] = new EquipmentItem(
				Id: slot.Id,
				Variant: slot.Variant,
				Stain0: slot.Stain0,
				Stain1: slot.Stain1);
		}

		var weaponData = native->DrawData.WeaponData[(int)DrawDataContainer.WeaponSlot.MainHand];
		var mainhandModel = weaponData.ModelId.Id;

		return new PcEntry(
			Name: character.Name.TextValue,
			HomeWorldId: homeWorld,
			ContentId: contentId,
			Kind: character.ObjectKind.ToString(),
			JobId: character.ClassJob.RowId,
			Level: character.Level,
			FCTag: character.CompanyTag.TextValue,
			TitleId: titleId,
			TerritoryId: territoryId,
			CurrentWorldId: worldId,
			TimeSeenUtc: DateTimeOffset.UtcNow.ToString("yyyy-MM-ddTHH:mm:ss.fffffffzzz"),
			Distance: MathF.Round(Vector3.Distance(playerPosition, position), 2),
			Position: [position.X, position.Y, position.Z],
			Customize: character.Customize.ToArray(),
			Equipment: equipment,
			MainhandModel: mainhandModel);
	}

	private static readonly string[] EquipmentSlotNames =
	{
		"Head", "Body", "Hands", "Legs", "Feet", "Ears", "Neck", "Wrists", "RFinger", "LFinger",
	};

	private sealed record PcEntry(
		string Name,
		uint HomeWorldId,
		ulong ContentId,
		string Kind,
		uint JobId,
		byte Level,
		string FCTag,
		ushort TitleId,
		uint TerritoryId,
		uint CurrentWorldId,
		string TimeSeenUtc,
		float Distance,
		float[] Position,
		byte[] Customize,
		Dictionary<string, EquipmentItem> Equipment,
		ushort MainhandModel);

	private sealed record EquipmentItem(ushort Id, byte Variant, byte Stain0, byte Stain1);
}
