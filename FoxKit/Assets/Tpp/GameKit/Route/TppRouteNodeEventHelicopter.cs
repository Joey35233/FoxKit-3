using System;
using Fox;
using Fox.Core.Utils;
using Fox.GameService;
using UnityEngine;

namespace Tpp.GameKit
{
	public partial class TppRouteNodeEventHelicopter
	{
		public override void OnDeserializeEntity(TaskLogger logger)
		{
			base.OnDeserializeEntity(logger);

			uint flags = extensions[0];
			
			leftDoorAction = (TppRouteEdgeEventHelicopter_DoorAction)(flags >> 0 & 0x3);
			rightDoorAction = (TppRouteEdgeEventHelicopter_DoorAction)(flags >> 2 & 0x3);
			landingGearAction = (TppRouteEdgeEventHelicopter_LandingGearAction)(flags >> 4 & 0x3);
			// DOOR_SIDE_NONE keeps the side set by an earlier event.
			defaultDoorSide = (TppRouteEdgeEventHelicopter_DoorSide)(flags >> 8 & 0x3);

			Debug.Assert((flags & ~0x33Fu) == 0);
			Debug.Assert(extensions[1] == 0 && extensions[2] == 0 && extensions[3] == 0);
		}

		public override void WriteExtensions(Span<uint> destination)
		{
			uint flags = 0;
			flags |= ((uint)leftDoorAction & 0x3) << 0;
			flags |= ((uint)rightDoorAction & 0x3) << 2;
			flags |= ((uint)landingGearAction & 0x3) << 4;
			flags |= ((uint)defaultDoorSide & 0x3) << 8;

			destination[0] = flags;
			destination[1] = 0;
			destination[2] = 0;
			destination[3] = 0;
		}
	}
}