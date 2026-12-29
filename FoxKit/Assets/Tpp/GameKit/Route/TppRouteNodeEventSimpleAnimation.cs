using System;
using Fox.Core.Utils;
using UnityEngine;

namespace Tpp.GameKit
{
	public partial class TppRouteNodeEventSimpleAnimation
	{
		public override void OnDeserializeEntity(TaskLogger logger)
		{
			base.OnDeserializeEntity(logger);
			
			// Plays the same idle as an event with no handler of its own. If set, a non-looping event ends with the
			// animation instead of after its time.
			endWithAnimation = extensions[0] != 0;
			
			Debug.Assert(extensions[0] <= 1);
			Debug.Assert(extensions[1] == 0 && extensions[2] == 0 && extensions[3] == 0);
		}

		public override void WriteExtensions(Span<uint> destination)
		{
			destination[0] = endWithAnimation ? 1u : 0u;
			destination[1] = 0;
			destination[2] = 0;
			destination[3] = 0;
		}
	}
}