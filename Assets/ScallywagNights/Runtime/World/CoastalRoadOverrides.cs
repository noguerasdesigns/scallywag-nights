using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Threading;
using UnityEngine;

namespace ScallywagNights.World
{
    // Native-cell overlays remove superseded, low causeway pavement over mapped water.
    // Original City bytes remain the input to skyline verification and Mirror City.
    internal static class CoastalRoadOverrides
    {
        [Serializable] sealed class Manifest
        {
            public int version;
            public string sourceWorldSha256,networkSha256;
            public Entry[] cells;
        }

        [Serializable] internal sealed class Entry
        {
            public string key,sourceSha256,overrideSha256;
            [NonSerialized] internal string path;
            [NonSerialized] int reported;

            // Called on the city loader worker. The path and manifest were resolved
            // on the main thread, and only byte/file/hash operations happen here.
            internal byte[] Apply(byte[] source)
            {
                try
                {
                    if(Hash(source)!=sourceSha256)throw new InvalidDataException("original cell hash changed");
                    var replacement=File.ReadAllBytes(path);
                    if(Hash(replacement)!=overrideSha256)throw new InvalidDataException("override hash changed");
                    return replacement;
                }
                catch(Exception error)
                {
                    if(Interlocked.Exchange(ref reported,1)==0)
                        Debug.LogWarning($"[coastal pavement] Retaining source cell {key}; rebuild its override ({error.Message}).");
                    return source;
                }
            }
        }

        static Dictionary<string,Entry> entries;
        static bool attempted;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset(){entries=null;attempted=false;}

        // Resolve before starting the loader task, keeping Unity path/JSON access
        // out of worker threads. A stale network disables the entire overlay set.
        internal static Entry ForCell(string key)
        {
            if(!attempted)
            {
                attempted=true;
                string folder=Path.Combine(Application.streamingAssetsPath,"Coastal");
                string file=Path.Combine(folder,"road-overrides.json");
                if(File.Exists(file))
                {
                    try
                    {
                        var manifest=JsonUtility.FromJson<Manifest>(File.ReadAllText(file));
                        if(manifest?.version!=1||manifest.cells==null)throw new InvalidDataException("invalid manifest");
                        if(manifest.sourceWorldSha256!=Hash(File.ReadAllBytes(Path.Combine(WorldData.CityFolder,"world.json"))))
                            throw new InvalidDataException("source world changed");
                        if(manifest.networkSha256!=Hash(File.ReadAllBytes(Path.Combine(folder,"network.json"))))
                            throw new InvalidDataException("bridge network changed");
                        var verified=new Dictionary<string,Entry>();
                        foreach(var entry in manifest.cells)
                        {
                            if(entry==null||string.IsNullOrEmpty(entry.key)||entry.key!=Path.GetFileName(entry.key)||verified.ContainsKey(entry.key))
                                throw new InvalidDataException("invalid or duplicate cell key");
                            entry.path=Path.Combine(folder,"RoadOverrides",entry.key+".bin");
                            verified.Add(entry.key,entry);
                        }
                        entries=verified;
                    }
                    catch(Exception error)
                    {
                        Debug.LogWarning($"[coastal pavement] Source cells retained; rebuild the native overrides ({error.Message}).");
                    }
                }
            }
            return entries!=null&&entries.TryGetValue(key,out var result)?result:null;
        }

        static string Hash(byte[] bytes)
        {
            using var sha=SHA256.Create();
            return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","").ToLowerInvariant();
        }
    }
}
