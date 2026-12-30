using System;
using System.Collections.Generic;
using System.IO;
using NotMyCompanion.Core;
using NotMyCompanion.UI;
using UnityEditor;
using UnityEngine;

namespace NotMyCompanion.EditorTools
{
    /// <summary>스테이지 배경과 문, 상자, 함정, 제단 그림의 임포트 설정을 맞추고, 배경마다 쓸 그림을 담은 에셋(SceneryArtSet)을 만든다.</summary>
    public static class SceneryArtImporter
    {
        private const string ArtSetPath = "Assets/Resources/" + SceneryArtSet.ResourcePath + ".asset";
        private const string ArtFolder = "Assets/Imported/Backgrounds/";

        // floorLine: 그림의 위쪽 끝에서 바닥이 시작하는 곳까지의 픽셀
        private static readonly (Scenery scenery, string picture, string closed, string open, int floorLine, Color floorColor)[] Sceneries =
        {
            (Scenery.Crypt, "stage01 wall.png", "stage01 close.png", "stage01 open.png", 742, new Color(0.10f, 0.08f, 0.105f)),
            (Scenery.Forest, "stage02 background.png", "stage02 close.png", "stage02 open.png", 700, new Color(0.10f, 0.075f, 0.07f)),
        };

        // anchor: 놓일 자리에 맞출 곳 (그림의 왼쪽 위에서 잰 픽셀). 상자와 제단은 밑면의 가운데, 함정은 안쪽 끝이고 덫은 고리 가운데의 조금 위다.
        // pixelsPerUnit: 월드 1 단위에 들어가는 픽셀. 상태가 바뀌어도 몸통의 크기가 그대로 보이게 그림마다 맞춘다.
        // brightness와 shadow: SceneryArtSet.Prop을 본다.
        private static readonly Dictionary<Scenery, (string file, Vector2 anchor, float pixelsPerUnit, float brightness, Vector2 shadowCenter, Vector2 shadowSize)[]> Props = new()
        {
            [Scenery.Crypt] = new[]
            {
                ("stage01 box close.png", new Vector2(762f, 957f), 635f, 0.72f, new Vector2(0.18f, 0.12f), new Vector2(2.45f, 0.85f)),
                ("stage01 box open.png", new Vector2(742f, 978f), 610f, 0.70f, new Vector2(0.18f, 0.12f), new Vector2(2.45f, 0.85f)),
                ("stage01 trap.png", new Vector2(512f, 152f), 600f, 0.74f, new Vector2(0.08f, -1.10f), new Vector2(1.95f, 2.90f)),
                ("stage01 activated trap.png", new Vector2(512f, 152f), 600f, 0.78f, new Vector2(0.08f, -1.10f), new Vector2(1.95f, 2.90f)),
                ("stage01 altar.png", new Vector2(592f, 1270f), 310f, 0.58f, new Vector2(0.30f, 0.34f), new Vector2(4.20f, 1.50f)),
            },
            [Scenery.Forest] = new[]
            {
                ("stage02 box close.png", new Vector2(758f, 992f), 635f, 0.82f, new Vector2(0.18f, 0.12f), new Vector2(2.45f, 0.85f)),
                ("stage02 box open.png", new Vector2(725f, 997f), 556f, 0.78f, new Vector2(0.18f, 0.12f), new Vector2(2.45f, 0.85f)),
                ("stage02 trap.png", new Vector2(887f, -52f), 690f, 0.76f, new Vector2(0.08f, -0.82f), new Vector2(2.70f, 1.05f)),
                ("stage02 activated trap.png", new Vector2(757f, 202f), 708f, 0.62f, new Vector2(0.08f, -0.84f), new Vector2(2.35f, 0.95f)),
                ("stage02 statue.png", new Vector2(427f, 1771f), 320f, 0.66f, new Vector2(0.28f, 0.24f), new Vector2(3.20f, 1.20f)),
            },
        };

        private static readonly Dictionary<Scenery, (Color color, float height)> AltarGlows = new()
        {
            [Scenery.Crypt] = (new Color(0.55f, 0.35f, 0.95f, 0.35f), 2.8f), // 오목한 윗면 위
            [Scenery.Forest] = (new Color(0.95f, 0.80f, 0.45f, 0.13f), 4.1f), // 모은 두 손
        };

        [MenuItem("Tools/Not my Companion/20. Import Stage Backgrounds")]
        public static string Import()
        {
            var artSet = AssetDatabase.LoadAssetAtPath<SceneryArtSet>(ArtSetPath);
            if (artSet == null)
            {
                artSet = ScriptableObject.CreateInstance<SceneryArtSet>();
                AssetDatabase.CreateAsset(artSet, ArtSetPath);
            }

            artSet.entries.Clear();
            foreach (var (scenery, picture, closed, open, floorLine, floorColor) in Sceneries)
            {
                var props = Array.ConvertAll(Props[scenery], prop => new SceneryArtSet.Prop
                {
                    sprite = ImportProp(prop.file, prop.anchor, prop.pixelsPerUnit),
                    brightness = prop.brightness,
                    shadowCenter = prop.shadowCenter,
                    shadowSize = prop.shadowSize,
                });
                artSet.entries.Add(new SceneryArtSet.Entry
                {
                    scenery = scenery,
                    picture = ImportPicture(picture),
                    floorLine = floorLine,
                    floorColor = floorColor,
                    closedDoor = ImportPicture(closed),
                    openDoor = ImportPicture(open),
                    closedChest = props[0],
                    openChest = props[1],
                    trap = props[2],
                    sprungTrap = props[3],
                    altar = props[4],
                    altarGlow = AltarGlows[scenery].color,
                    altarGlowHeight = AltarGlows[scenery].height,
                });
            }

            EditorUtility.SetDirty(artSet);
            AssetDatabase.SaveAssetIfDirty(artSet);
            return $"Imported {Sceneries.Length} backgrounds.";
        }

        private static Sprite ImportPicture(string file)
        {
            if (!File.Exists(ArtFolder + file))
                throw new InvalidOperationException($"배경 그림이 없습니다: {ArtFolder + file}. Assets/Imported 저장소를 먼저 받으세요.");
            return BuildingOutlineBaker.ImportSprite(ArtFolder + file, false);
        }

        private static Sprite ImportProp(string file, Vector2 anchor, float pixelsPerUnit)
        {
            var size = ImportPicture(file).rect.size;
            var importer = (TextureImporter)AssetImporter.GetAtPath(ArtFolder + file);
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = new Vector2(anchor.x / size.x, 1f - anchor.y / size.y);
            settings.spritePixelsPerUnit = pixelsPerUnit;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(ArtFolder + file);
        }
    }
}
