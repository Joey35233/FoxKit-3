using System;
using Fox;
using Fox.Core.Utils;
using Fox.GameService;
using UnityEngine;

namespace Tpp.GameKit
{
	public partial class TppRouteEdgeEventHelicopter
	{
		public override void OnDeserializeEntity(TaskLogger logger)
		{
			base.OnDeserializeEntity(logger);

			uint flags = extensions[0];
			
			leftDoorAction = (TppRouteEdgeEventHelicopter_DoorAction)(flags >> 0 & 0x3);
			rightDoorAction = (TppRouteEdgeEventHelicopter_DoorAction)(flags >> 2 & 0x3);
			landingGearAction = (TppRouteEdgeEventHelicopter_LandingGearAction)(flags >> 4 & 0x3);
			directionType = (TppRouteEdgeEventHelicopter_DirectionType)(flags >> 6 & 0x3);
			// DOOR_SIDE_NONE keeps the side set by an earlier event.
			defaultDoorSide = (TppRouteEdgeEventHelicopter_DoorSide)(flags >> 8 & 0x3);
			setTargetSpeed = (flags >> 10 & 1) != 0;

			direction = unchecked((int)extensions[1]);
			
			targetSpeed = unchecked((int)extensions[2]) * 1000f / 3600f;
			
			changeTime = unchecked((int)extensions[3]);
		}

		public override void WriteExtensions(Span<uint> destination)
		{
			uint flags = 0;
			flags |= ((uint)leftDoorAction & 0x3) << 0;
			flags |= ((uint)rightDoorAction & 0x3) << 2;
			flags |= ((uint)landingGearAction & 0x3) << 4;
			flags |= ((uint)directionType & 0x3) << 6;
			flags |= ((uint)defaultDoorSide & 0x3) << 8;
			flags |= (setTargetSpeed ? 1u : 0u) << 10;

			destination[0] = flags;
			destination[1] = unchecked((uint)direction);
			destination[2] = unchecked((uint)Mathf.RoundToInt(targetSpeed * 3600f / 1000f));
			destination[3] = unchecked((uint)Mathf.RoundToInt(changeTime));
		}
	}
}