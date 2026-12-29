using System;
using Fox.Core.Utils;
using UnityEngine;

namespace Tpp.GameKit
{
	public partial class TppRouteEdgeEventChase
	{
		public override void OnDeserializeEntity(TaskLogger logger)
		{
			base.OnDeserializeEntity(logger);
			
			// Use farSpeed if >= farDistance, else nearSpeed
			farSpeed = extensions[0] / 100f;
			nearSpeed = extensions[1] / 100f;
			farDistance = extensions[2] / 100f;
			
			Debug.Assert(extensions[3] == 0);
		}

		public override void WriteExtensions(Span<uint> destination)
		{
			destination[0] = (uint)Mathf.RoundToInt(farSpeed * 100f);
			destination[1] = (uint)Mathf.RoundToInt(nearSpeed * 100f);
			destination[2] = (uint)Mathf.RoundToInt(farDistance * 100f);
			destination[3] = 0;
		}
	}
}