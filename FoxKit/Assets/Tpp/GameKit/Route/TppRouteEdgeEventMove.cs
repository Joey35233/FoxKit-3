using System;
using Fox.Core.Utils;
using UnityEngine;

namespace Tpp.GameKit
{
	public partial class TppRouteEdgeEventMove
	{
		public override void OnDeserializeEntity(TaskLogger logger)
		{
			base.OnDeserializeEntity(logger);
			
			// For animal heards, their radius in centimeters. For other routers with sight move paths, the time to reach the next point in seconds. 
			// 0 -> 3 m for herds, 5 s for sight move paths, no delay for helicopter gunner.
			time_or_animalHerdRadius = extensions[0] / 100f;
			
			Debug.Assert(extensions[1] == 0 && extensions[2] == 0 && extensions[3] == 0);
		}

		public override void WriteExtensions(Span<uint> destination)
		{
			destination[0] = (uint)Mathf.RoundToInt(time_or_animalHerdRadius * 100f);
			destination[1] = 0;
			destination[2] = 0;
			destination[3] = 0;
		}
	}
}