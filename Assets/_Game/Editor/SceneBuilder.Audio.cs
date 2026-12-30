using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LucDiaMoi.Audio;
using UnityEditor;
using UnityEngine;

namespace LucDiaMoi.EditorTools
{
    /// <summary>Phần dựng âm thanh: danh sách tiếng động, nhạc và tiếng môi trường.</summary>
    public static partial class SceneBuilder
    {
        const string AudioFolder = Root + "/Audio";

        static void CreateAudio()
        {
            var go = new GameObject("Âm thanh");
            Assign(go.AddComponent<GameAudio>(), ("bank", CreateSoundBank()));

            var music = go.AddComponent<MusicPlayer>();
            AssignArray(music, "zoneMusic", Clips("Music/nhac_", "rung", "tuyet", "bien", "sa_mac", "dung_nham"));
            AssignArray(music, "zoneAmbience", Clips("Ambience/moi_truong_", "rung", "tuyet", "bien", "sa_mac", "dung_nham"));
            Assign(music,
                ("nightMusic", Clip("Music/nhac_dem.ogg")), ("bossMusic", Clip("Music/nhac_trum.ogg")),
                ("nightAmbience", Clip("Ambience/moi_truong_dem.ogg")), ("stormAmbience", Clip("Ambience/moi_truong_bao.ogg")),
                ("underwaterAmbience", Clip("Ambience/moi_truong_duoi_nuoc.ogg")), ("fireAmbience", Clip("Ambience/lua_trai.ogg")));
        }

        static AudioClip[] Clips(string prefix, params string[] names) => names.Select(name => Clip(prefix + name + ".ogg")).ToArray();

        static AudioClip Clip(string file)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioFolder}/{file}");
            if (clip == null) throw new FileNotFoundException("Thiếu âm thanh: " + file);
            return clip;
        }

        /// <summary>Tiếng nào đã có trong danh sách thì giữ nguyên, chỉ thêm những tiếng còn thiếu.</summary>
        static SoundBank CreateSoundBank()
        {
            var bank = LoadOrCreate<SoundBank>(Root + "/Data/TiengDong.asset", b => b.sounds = Array.Empty<SoundBank.Sound>());
            var sounds = new List<SoundBank.Sound>(bank.sounds);

            // Tên file, âm lượng, giọng lệch bao nhiêu phần, nghe được xa bao nhiêu ô.
            void Add(Sfx id, string file, float volume, float spread = .07f, float range = 13f)
            {
                if (sounds.Exists(sound => sound.id == id)) return;
                sounds.Add(new SoundBank.Sound { name = id.ToString(), id = id, clips = Variants(file), volume = volume, pitchSpread = spread, range = range });
            }

            Add(Sfx.Swing, "swing", .3f, .1f, 9f);
            Add(Sfx.Slash, "slash", .42f, .08f, 10f);
            Add(Sfx.Chop, "chop", .7f);
            Add(Sfx.TreeFall, "tree_fall", .8f, .05f, 18f);
            Add(Sfx.Mine, "mine", .62f);
            Add(Sfx.RockBreak, "rock_break", .75f, .05f, 16f);
            Add(Sfx.Pick, "pick", .6f, .08f, 9f);
            Add(Sfx.Hit, "hit", .7f);
            Add(Sfx.Hurt, "hurt", .65f);
            Add(Sfx.Die, "die", .8f, .03f, 16f);
            Add(Sfx.Eat, "eat", .7f);
            Add(Sfx.Drink, "drink", .7f);
            Add(Sfx.Pickup, "pickup", .6f, .04f);
            Add(Sfx.Craft, "craft", .65f, .03f);
            Add(Sfx.Equip, "equip", .65f, .04f);
            Add(Sfx.Place, "place", .75f);
            Add(Sfx.BuildHit, "build_hit", .65f, .08f, 15f);
            Add(Sfx.BuildBreak, "build_break", .8f, .05f, 18f);
            Add(Sfx.DoorOpen, "door_open", .55f, .05f, 11f);
            Add(Sfx.DoorClose, "door_close", .6f, .05f, 11f);
            Add(Sfx.ChestOpen, "chest_open", .6f, .03f);
            Add(Sfx.ChestClose, "chest_close", .6f, .03f);
            Add(Sfx.Cook, "cook", .7f);
            Add(Sfx.Fuel, "fuel", .7f);
            Add(Sfx.Click, "click", .4f, .02f);
            Add(Sfx.Fail, "fail", .45f, 0);
            Add(Sfx.Good, "good", .55f, 0);
            Add(Sfx.Danger, "danger", .6f, 0);
            Add(Sfx.Chat, "chat", .45f, .02f);
            Add(Sfx.StepGrass, "step_grass", .26f, .12f, 8f);
            Add(Sfx.StepSand, "step_sand", .26f, .12f, 8f);
            Add(Sfx.StepSnow, "step_snow", .34f, .1f, 8f);
            Add(Sfx.StepStone, "step_stone", .28f, .12f, 8f);
            Add(Sfx.Splash, "splash", .36f, .12f, 10f);
            Add(Sfx.Plunge, "plunge", .65f);
            Add(Sfx.Paddle, "paddle", .42f, .1f, 11f);
            Add(Sfx.Chicken, "chicken", .5f, .12f, 11f);
            Add(Sfx.Boar, "boar", .65f, .1f, 14f);
            Add(Sfx.Wolf, "wolf", .7f, .1f, 15f);
            Add(Sfx.Bite, "bite", .65f, .1f);
            Add(Sfx.Howl, "howl", .7f, .03f, 40f);
            Add(Sfx.Bear, "bear", .8f, .08f, 16f);
            Add(Sfx.Deer, "deer", .5f, .1f);
            Add(Sfx.Croc, "croc", .7f, .08f, 14f);
            Add(Sfx.Crab, "crab", .5f, .1f, 10f);
            Add(Sfx.Rustle, "rustle", .7f, .08f, 12f);
            Add(Sfx.Scorpion, "scorpion", .65f, .08f, 14f);
            Add(Sfx.Hiss, "hiss", .65f, .08f, 14f);
            Add(Sfx.Shark, "shark", .7f, .06f, 14f);
            Add(Sfx.Monster, "monster", .85f, .05f, 22f);
            Add(Sfx.AnimalDie, "animal_die", .6f, .12f);
            Add(Sfx.Giant, "giant", .9f, .04f, 28f);
            Add(Sfx.Slam, "slam", .9f, .05f, 24f);
            Add(Sfx.RockLand, "rock_land", .8f, .07f, 20f);
            Add(Sfx.Flame, "flame", .7f, .07f, 15f);

            if (sounds.Count == bank.sounds.Length) return bank;
            bank.sounds = sounds.ToArray();
            EditorUtility.SetDirty(bank);
            return bank;
        }

        /// <summary>Một file tên đúng như vậy, hoặc nhiều file đánh số từ 0: chop_0, chop_1...</summary>
        static AudioClip[] Variants(string file)
        {
            var single = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioFolder}/Sfx/{file}.wav");
            if (single != null) return new[] { single };
            var many = new List<AudioClip>();
            while (true)
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioFolder}/Sfx/{file}_{many.Count}.wav");
                if (clip == null) break;
                many.Add(clip);
            }
            return many.Count > 0 ? many.ToArray() : throw new FileNotFoundException("Thiếu tiếng động: " + file);
        }
    }
}
