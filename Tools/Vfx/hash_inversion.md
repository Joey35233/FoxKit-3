# Recovering part of a VFX property name

The TPP property code exposes 48 bits of a 64-bit hash. Many strings have the same code. This method fills a gap in a guessed spelling and produces candidates for review. It cannot prove which spelling the author wrote.

The [forward implementation](search.cpp) implements the Fox variant of CityHash. Two layouts allow a missing block of characters to be solved directly. The lengths below exclude the terminal zero.

| ASCII characters | Guess | Recover |
|---|---|---|
| 8–15 | First character and final seven | Up to seven characters between them |
| 24–31 | First 16 characters and final seven | Up to eight characters between them |

For 16–23 characters, the first 16 characters and final seven already cover every byte. Use forward hashing for those guesses. Longer inputs starting at 32 characters use a different CityHash branch.

## Layout for 24–31 characters

Guess the first 16 characters and the last seven. The final zero byte participates in CityHash. Let `L` be the text length and `n = L + 1`. Read unsigned little-endian words of eight bytes using half-open ranges.

| Word | Bytes | Known from |
|---|---|---|
| A | `[0, 8)` | First half of prefix |
| B | `[8, 16)` | Second half of prefix |
| D | `[n-16, n-8)` | Solve this word |
| C | `[n-8, n)` | Seven-character suffix and zero |

For 31 characters, D fills eight unknown bytes. At shorter lengths, the first `32 - n` bytes of D must agree with the end of the prefix. This leaves `L - 23` new characters. For example, the 28-character control below recovers `oveSc` between `rotateDirectionM` and `aleZMax`. The other three bytes of D repeat `onM` from the prefix.

## Undoing the hash

All arithmetic wraps modulo 2⁶⁴. The following identities make the search practical.

- Each multiplier we need to undo is odd. It has a multiplicative inverse modulo 2⁶⁴.
- `mix(x) = x XOR (x >> 47)` is its own inverse. A second shift by 47 discards all remaining bits.
- With its second operand fixed, `combine(a, b)` can be undone by reversing its multiplications, mixes and XORs in order.

Enumerate the 65,536 possible high words above the 48-bit target. Undo the outer combine with the seed `(first_byte << 16) + L`, then add back `k2`. The resulting 64-bit CityHash is itself a combine. Its second operand depends only on A, B, C and n. Undo that combine, subtract the two known rotations and multiply by the inverse of `k0` to recover D.

## Reproduce the long-name controls

Run this example with Python 3.8 or later. The assertions verify all three known names in the candidate stream. The optimized search also ran each candidate back through the independent C++ forward hash.

```python
mod = 1 << 64
mask = mod - 1
k0, k1 = 0xc3a5c85c97cb3127, 0xb492b66fbe98f273
k2, k3 = 0x9ae16a3b2f90404f, 0xc949d7c7509e6557
mi = pow(0x9ddfea08eb382d69, -1, mod)
ki = pow(k0, -1, mod)

def mix(x):
    x &= mask
    return x ^ (x >> 47)

def undo(h, b):
    x = mix(h * mi)
    x = mix((x * mi) ^ b)
    return ((x * mi) ^ b) & mask

def ror(x, r):
    x &= mask
    return ((x >> r) | (x << (64 - r))) & mask

def recover(target, prefix, suffix, length):
    assert 0 <= target < 1 << 48 and 24 <= length <= 31
    assert len(prefix) == 16 and len(suffix) == 7
    p = prefix.encode("ascii")
    n = length + 1
    a = int.from_bytes(p[:8], "little") * k1
    b = int.from_bytes(p[8:], "little")
    c = int.from_bytes(suffix.encode("ascii") + b"\0", "little") * k2
    y = (a + ror(b ^ k3, 20) - c + n) & mask
    known = ror(a - b, 43) + ror(c, 30)
    seed = (p[0] << 16) + length
    for high in range(1 << 16):
        city = (undo(target | (high << 48), seed) + k2) & mask
        d = ((undo(city, y) - known) * ki & mask).to_bytes(8, "little")
        if d[:32-n] == p[n-16:] and d.isalpha():
            yield prefix + d[32-n:].decode("ascii") + suffix

assert "rotateDirectionMoveScaleSideMax" in recover(
    0x0E8C8C3C9820, "rotateDirectionM", "SideMax", 31)
assert "rotateDirectionMoveScaleZMax" in recover(
    0xAC4778176DC8, "rotateDirectionM", "aleZMax", 28)
assert "rotateDirectionAxisScaleLookUp" in recover(
    0x1AD1B4A484CB, "rotateDirectionA", "eLookUp", 30)
```

## Solve the first word for 8–15 characters

For these lengths, the inner hash is `combine(first, ror(tail + n, n)) XOR tail`. The final seven characters and terminal zero determine `tail`. The seed still requires the initial character. For each possible high word, undo the outer combine as before, XOR the resulting CityHash with the tail, then undo the inner combine. The result gives the entire first eight bytes.

Check the initial character and the overlap before joining the words. For example, `lineOrbitType` is 13 characters. The two bytes `bi` belong to both `lineOrbi` and `bitType`. Run this block after the preceding example.

```python
def recover_short(target, initial, suffix, length):
    assert 0 <= target < 1 << 48 and 8 <= length <= 15
    assert len(initial) == 1 and len(suffix) == 7
    n = length + 1
    end = suffix.encode("ascii") + b"\0"
    tail = int.from_bytes(end, "little")
    y = ror(tail + n, n)
    seed = (ord(initial) << 16) + length
    for high in range(1 << 16):
        city = (undo(target | (high << 48), seed) + k2) & mask
        first = undo(city ^ tail, y).to_bytes(8, "little")
        if first[n-8:] != end[:16-n]:
            continue
        name = first[:n-8] + end[:7]
        if name.startswith(initial.encode("ascii")) and name.isalpha():
            yield name.decode("ascii")

assert "cameraOffsetPos" in recover_short(0x967A73D22AD2, "c", "fsetPos", 15)
assert "lineOrbitType" in recover_short(0x9444ECCE68E7, "l", "bitType", 13)
```

## Reviewing results

The [CameraCorrection investigation](unresolved_properties.md#fxcameracorrectionvectornode) tested `rotateDirection` followed by A through M and the prefix `positionOffsetLe`, with 36,006 candidate suffixes and eight lengths. The letter filter on D is a search heuristic. It excludes digits and underscores there. The controls were tested separately from the unresolved slots' strict alphabetical bounds.

For slots 3–5, require a candidate strictly after `positionOffsetLength` and before `rotateDirectionMoveScaleSideMax`. Recompute its full 48-bit code, check the low 32 bits against the slot, and look for independent evidence in engine terminology, sibling fields or behavior. The inversion pass produced many accidental matches. The later GZ-guided forward search resolved all three names. Only `rotateDirectionAxisScaleLookUp` fits either inversion range. Its correct seven-character suffix is `eLookUp` and its prefix is `rotateDirectionA`.

## Search of the 18 IDs with confirmed downstream uses

The [runtime audit](unresolved_properties.md#which-unknown-properties-affect-behavior) identifies the targets. This search excluded setup-only reads, length checks and IDs lacking a full 48-bit code.

The short pass tried every lowercase initial allowed by each table interval, using suffixes from the VFX dictionary and combinations of terms suggested by the consuming functions. A wider pass for lengths 12–15 paired selected initials with endings from English words and engine identifiers. The long pass combined 16-character prefixes and seven-character endings within each node family. For example, the SoundCall hypotheses included `enableSoundEvent` and `enableSoundStart` with endings from effect loops and particle creation. Forward searches supplemented the inversion passes, including lengths 16–23.

The two methods recovered all 246 alphabetic names with full hashes in the supported ranges when given their actual boundary characters and lengths. This control tests the arithmetic. In a blind search, choosing the wrong boundary characters excludes the correct name before inversion begins. Conversely, unrelated names can pass the hash and ordering tests. Compare the recovered portion itself against terms in the executable and related properties. A plausible prefix and ending supplied by the search are weak evidence.

Across four passes the worker tested 1,708,891,570,176 combinations of target, boundary guesses, length and missing high word, including repeated guesses. After checking identifier characters, strict table bounds and the forward hash, 346,819 distinct candidate strings remained. None provided convincing evidence of an original spelling. All 18 IDs remain unresolved.
