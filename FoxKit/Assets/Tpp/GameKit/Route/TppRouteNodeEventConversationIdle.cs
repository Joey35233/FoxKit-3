using System;
using Fox;
using Fox.Core.Utils;
using UnityEngine;

namespace Tpp.GameKit
{
	public partial class TppRouteNodeEventConversationIdle
	{
		public override void OnDeserializeEntity(TaskLogger logger)
		{
			base.OnDeserializeEntity(logger);
			
			GameKitModule.ConversationLabelIdMap.Resolve(HashingBitConverter.ToStrCode32(extensions[0]), out conversationLabel);

			GameKitModule.CharacterIdMap.Resolve(HashingBitConverter.ToStrCode((ulong)extensions[2] << 32 | extensions[1]), out friendCharacterId);

			// Zero means unlimited range.
			range = extensions[3] / 10f;
		}

		public override void WriteExtensions(Span<uint> destination)
		{
			GameKitModule.ConversationLabelIdMap.Add(conversationLabel);
			GameKitModule.CharacterIdMap.Add(friendCharacterId);

			ulong friendCharacterHash = HashingBitConverter.StrCodeToUInt64(new StrCode(friendCharacterId));

			destination[0] = HashingBitConverter.StrCode32ToUInt32(new StrCode32(conversationLabel));
			destination[1] = (uint)(friendCharacterHash & 0xFFFFFFFF);
			destination[2] = (uint)(friendCharacterHash >> 32);
			destination[3] = (uint)Mathf.RoundToInt(range * 10f);
		}
	}
}