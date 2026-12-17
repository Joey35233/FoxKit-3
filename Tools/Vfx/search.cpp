// C++17 worker for crack.py. All inputs are ASCII, on little-endian hosts.
#include <algorithm>
#include <atomic>
#include <cstdint>
#include <cstring>
#include <fstream>
#include <iostream>
#include <mutex>
#include <stdexcept>
#include <string>
#include <string_view>
#include <thread>
#include <vector>

using namespace std;
using Word = uint64_t;

// Short-input branches of the CityHash revision used by Fox.Kernel.
// The hashed bytes include the terminal zero, but the seed length excludes it.
constexpr Word k0 = 0xc3a5c85c97cb3127ULL, k1 = 0xb492b66fbe98f273ULL;
constexpr Word k2 = 0x9ae16a3b2f90404fULL, k3 = 0xc949d7c7509e6557ULL;

template<class T = Word>
T load(const char* p)
{
    T value;
    memcpy(&value, p, sizeof(value));
    return value;
}

Word rotateRight(Word x, unsigned n) { return (x >> n) | (x << (64 - n)); }
Word mix(Word x) { return x ^ (x >> 47); }

Word combine(Word a, Word b)
{
    constexpr Word m = 0x9ddfea08eb382d69ULL;
    return mix((mix((a ^ b) * m) ^ b) * m) * m;
}

Word city(const char* p, size_t n)
{
    if (n < 4)
        return mix((p[0] + p[n / 2] * 256) * k2 ^ n * k3) * k2;
    if (n <= 8)
        return combine(n + Word(load<uint32_t>(p)) * 8, load<uint32_t>(p + n - 4));
    if (n <= 16)
    {
        Word tail = load(p + n - 8);
        return combine(load(p), rotateRight(tail + n, n)) ^ tail;
    }
    if (n <= 32)
    {
        Word a = load(p) * k1, b = load(p + 8);
        Word c = load(p + n - 8) * k2, d = load(p + n - 16) * k0;
        return combine(rotateRight(a - b, 43) + rotateRight(c, 30) + d,
                       a + rotateRight(b ^ k3, 20) - c + n);
    }
    Word z = load(p + 24), a = load(p) + (n + load(p + n - 16)) * k0;
    Word b = rotateRight(a + z, 52), c = rotateRight(a, 37);
    a += load(p + 8);
    c += rotateRight(a, 7);
    a += load(p + 16);
    Word vf = a + z, vs = b + rotateRight(a, 31) + c;
    a = load(p + 16) + load(p + n - 32);
    z = load(p + n - 8);
    b = rotateRight(a + z, 52);
    c = rotateRight(a, 37);
    a += load(p + n - 24);
    c += rotateRight(a, 7);
    a += load(p + n - 16);
    Word wf = a + z, ws = b + rotateRight(a, 31) + c;
    return mix(mix((vf + ws) * k2 + (wf + vs) * k0) * k0 + vs) * k2;
}

Word stringId(const char* p, size_t length)
{
    return combine(city(p, length + 1) - k2, (p[0] << 16) + length) & 0xffffffffffffULL;
}

struct Target
{
    string code, lower, upper;
    Word id;

    bool matches(Word hash) const
    {
        return id == (code.size() == 8 ? uint32_t(hash) : hash);
    }
};

struct Search
{
    vector<Target> targets;
    vector<vector<string>> parts;
    bool possible[65536] = {};
    atomic<size_t> next{0}, total{0};
    mutable mutex output;

    void run()
    {
        char buffer[64];
        size_t count = 0;
        while (true)
        {
            size_t i = next++;
            if (i >= parts.front().size())
                break;
            auto& prefix = parts.front()[i];
            memcpy(buffer, prefix.data(), prefix.size());
            expand(buffer, prefix.size(), 1, count);
        }
        total += count;
    }

    void expand(char* buffer, size_t length, size_t depth, size_t& count) const
    {
        // All completions lie between prefix and prefix + '~'. Skip disjoint
        // branches and avoid per-word comparisons inside a complete interval.
        string_view prefix(buffer, length);
        bool overlap = false, interior = false;
        for (const Target& t : targets)
        {
            if (prefix >= t.upper || prefix < string_view(t.lower).substr(0, length))
                continue;
            overlap = true;
            if (prefix > t.lower && prefix < string_view(t.upper).substr(0, length))
            {
                interior = true;
                break;
            }
        }
        if (!overlap)
            return;
        for (const auto& word : parts[depth])
        {
            size_t n = length + word.size();
            if (n > 63)
                continue;
            memcpy(buffer + length, word.data(), word.size());
            if (depth + 1 < parts.size())
            {
                expand(buffer, n, depth + 1, count);
                continue;
            }
            string_view name(buffer, n);
            auto inside = [&](const Target& t) { return t.lower < name && name < t.upper; };
            if (!n || (!interior && none_of(targets.begin(), targets.end(), inside)))
                continue;
            buffer[n] = 0;
            ++count;
            Word hash = stringId(buffer, n);
            if (!possible[uint16_t(hash)])
                continue;
            for (const Target& t : targets)
                if (t.matches(hash) && inside(t))
                {
                    lock_guard<mutex> lock(output);
                    cout << t.code << ' ' << name << '\n';
                }
        }
    }
};

int main(int argc, char** argv) try
{
    if (argc < 2)
        throw runtime_error("Run via crack.py");
    ifstream known(argv[1]);
    string code, name;
    size_t verified = 0;
    while (known >> code >> name)
    {
        Target t{code.substr(2), "", "", stoull(code, nullptr, 16)};
        if (name.empty() || name.size() > 63 || !t.matches(stringId(name.c_str(), name.size())))
            throw runtime_error("Hash mismatch for " + name);
        ++verified;
    }
    if (!verified || !known.eof())
        throw runtime_error("Cannot read dictionary");
    if (argc == 2)
    {
        cerr << "Verified " << verified << " names\n";
        return 0;
    }
    if (argc < 6)
        throw runtime_error("Expected targets, thread count and at least two word lists");
    Search search;
    ifstream ids(argv[2]);
    Target t;
    while (ids >> t.code >> t.lower >> t.upper)
    {
        t.id = stoull(t.code, nullptr, 16);
        search.targets.push_back(t);
        search.possible[uint16_t(t.id)] = true;
    }
    if (search.targets.empty())
        throw runtime_error("Missing targets");
    for (int i = 4; i < argc; ++i)
    {
        auto& list = search.parts.emplace_back();
        ifstream file(argv[i]);
        while (getline(file, name))
            if (name.size() <= 63)
                list.push_back(name);
        if (list.empty())
            throw runtime_error("Empty list " + string(argv[i]));
    }
    vector<thread> workers;
    unsigned jobs = min<size_t>(stoul(argv[3]), search.parts.front().size());
    for (unsigned i = 1; i < jobs; ++i)
        workers.emplace_back([&] { search.run(); });
    search.run();
    for (auto& worker : workers)
        worker.join();
    cerr << search.total << " hashes\n";
    return 0;
}
catch (const exception& e)
{
    cerr << e.what() << '\n';
    return 1;
}
