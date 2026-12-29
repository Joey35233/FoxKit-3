using System;
using Fox;
using Fox.Core.Utils;
using Fox.Geo;
using UnityEngine;

namespace Tpp.GameKit
{
	public partial class TppRouteEdgeEventVehicleMove
	{
		public override void OnDeserializeEntity(TaskLogger logger)
		{
			base.OnDeserializeEntity(logger);

			GeoModule.RailIdMap.Resolve(HashingBitConverter.ToStrCode32(extensions[0]), out string resolvedId);
			
			railId = resolvedId;
			
			kph = extensions[1] / 100f * 1000f / 3600f;

			// Edge versions of VehicleFire and VehicleAntiPlayerAim. Both together are VehicleAntiPlayerFire.
			uint flags = extensions[2];
			fire = (flags >> 0 & 1) != 0;
			antiPlayerAim = (flags >> 1 & 1) != 0;
			
			Debug.Assert(flags >> 2 == 0);
			Debug.Assert(extensions[3] == 0);
		}

		public override void WriteExtensions(Span<uint> destination)
		{
			GeoModule.RailIdMap.Add(railId);

			destination[0] = HashingBitConverter.StrCode32ToUInt32(new StrCode32(railId));
			destination[1] = (uint)Mathf.RoundToInt(kph * 3600f / 1000f * 100f);
			destination[2] = (fire ? 1u : 0u) << 0 | (antiPlayerAim ? 1u : 0u) << 1;
			destination[3] = 0;
		}
	}
}