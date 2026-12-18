using System;
using System.Collections;
using System.Collections.Generic;
using Tilevault.Core;
using Tilevault.Game.Services;
using Tilevault.Game.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Tilevault.Game.Presentation
{
    // Animation is advisory: the view resyncs from the board afterwards, so display and rules never disagree.
    public sealed class BoardView : MonoBehaviour
    {
        public const float MoveDuration = 0.105f;
        const float GrowInDuration = 0.11f;
        const float MergePopStrength = 0.22f;
        const float GapFraction = 0.022f;
        const float FallbackSide = 600f;
        const int BackdropRadius = 14;
        const int CellRadius = 10;

        RectTransform root;
        RectTransform cellLayer;
        RectTransform tileLayer;
        Image backdrop;

        readonly List<Image> emptyCells = new List<Image>();
        readonly Dictionary<int, TileView> tiles = new Dictionary<int, TileView>();
        readonly List<TileView> recycled = new List<TileView>();

        Theme theme;
        int size;
        float cellSize;
        float gap;

        public event Action<int, int> TileTapped;

        public bool Animating { get; private set; }

        public static BoardView Create(Transform parent, Theme theme)
        {
            RectTransform rt = UIFactory.Rect("BoardView", parent);
            var view = rt.gameObject.AddComponent<BoardView>();
            view.root = rt;
            view.theme = theme;

            view.backdrop = rt.gameObject.AddComponent<Image>();
            view.backdrop.sprite = SpriteFactory.RoundedRect(BackdropRadius);
            view.backdrop.type = Image.Type.Sliced;
            view.backdrop.color = theme.GridBackground;

            view.cellLayer = UIFactory.Fill(UIFactory.Rect("Cells", rt));
            view.tileLayer = UIFactory.Fill(UIFactory.Rect("Tiles", rt));

            return view;
        }

        public void SetTheme(Theme newTheme)
        {
            theme = newTheme;
            backdrop.color = theme.GridBackground;
            foreach (Image cell in emptyCells) cell.color = theme.EmptyCell;
        }

        public void Build(int boardSize)
        {
            size = boardSize;
            RecycleAll();

            foreach (Image cell in emptyCells)
                if (cell != null) Destroy(cell.gameObject);
            emptyCells.Clear();

            Measure();

            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                Image cell = UIFactory.Panel(cellLayer, theme.EmptyCell, CellRadius, $"Cell_{x}_{y}");
                cell.raycastTarget = false;
                var rt = (RectTransform)cell.transform;
                rt.anchorMin = rt.anchorMax = Vector2.zero;
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(cellSize, cellSize);
                rt.anchoredPosition = PositionOf(x, y);
                emptyCells.Add(cell);
            }
        }

        void Measure()
        {
            float side = Mathf.Min(root.rect.width, root.rect.height);
            // Before the first layout pass the rect is still zero.
            if (side <= 1f) side = FallbackSide;

            gap = side * GapFraction;
            cellSize = (side - gap * (size + 1)) / size;
        }

        Vector2 PositionOf(int x, int y)
        {
            float left = gap + x * (cellSize + gap) + cellSize * 0.5f;
            float bottom = gap + y * (cellSize + gap) + cellSize * 0.5f;
            return new Vector2(left, bottom);
        }

        int KeyOf(int x, int y) => y * size + x;

        public void SyncFrom(Board board)
        {
            if (board.Size != size) Build(board.Size);
            Measure();

            RecycleAll();

            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                Cell cell = board[x, y];
                if (cell.IsEmpty) continue;

                TileView tile = Take();
                if (cell.IsStone) tile.SetStone(cell, theme, cellSize);
                else tile.SetTile(cell.Value, theme, cellSize);

                tile.SetAnchoredPosition(PositionOf(x, y));
                tiles[KeyOf(x, y)] = tile;
                WireTap(tile, x, y);
            }

            for (int i = 0; i < emptyCells.Count; i++)
            {
                int x = i % size, y = i / size;
                var rt = (RectTransform)emptyCells[i].transform;
                rt.sizeDelta = new Vector2(cellSize, cellSize);
                rt.anchoredPosition = PositionOf(x, y);
            }
        }

        void WireTap(TileView tile, int x, int y)
        {
            var trigger = tile.GetComponent<EventTrigger>();
            if (trigger == null) trigger = tile.gameObject.AddComponent<EventTrigger>();
            trigger.triggers.Clear();

            var entry = new EventTrigger.Entry { eventID = EventTriggerType.PointerClick };
            entry.callback.AddListener(_ => TileTapped?.Invoke(x, y));
            trigger.triggers.Add(entry);
        }

        public IEnumerator AnimateMove(MoveResult result, Board board, Action onComplete)
        {
            Animating = true;

            var moving = new List<(TileView view, Vector2 from, Vector2 to, bool merged)>();

            foreach (TileMove m in result.Moves)
            {
                int key = KeyOf(m.FromX, m.FromY);
                if (!tiles.TryGetValue(key, out TileView view)) continue;
                tiles.Remove(key);

                moving.Add((view, PositionOf(m.FromX, m.FromY), PositionOf(m.ToX, m.ToY), m.Merged));

                // Merging tiles slide over the top of the tile they land on.
                if (m.Merged) view.transform.SetAsLastSibling();
            }

            float elapsed = 0f;
            while (elapsed < MoveDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / MoveDuration);
                float eased = 1f - (1f - t) * (1f - t);   // ease-out, so tiles arrive settled

                foreach (var m in moving)
                    if (m.view != null)
                        m.view.SetAnchoredPosition(Vector2.LerpUnclamped(m.from, m.to, eased));

                yield return null;
            }

            // These left `tiles` when the move started, so RecycleAll cannot see them.
            foreach (var m in moving)
            {
                if (m.view == null) continue;
                m.view.gameObject.SetActive(false);
                recycled.Add(m.view);
            }

            SyncFrom(board);

            // Pop whatever the move produced, now that positions are authoritative.
            foreach (TileMove m in result.Moves)
            {
                if (!m.Merged) continue;
                if (tiles.TryGetValue(KeyOf(m.ToX, m.ToY), out TileView grown))
                    grown.Pop(MergePopStrength);
            }

            if (result.Spawn.HasValue)
            {
                TileSpawn s = result.Spawn.Value;
                if (tiles.TryGetValue(KeyOf(s.X, s.Y), out TileView spawned))
                {
                    spawned.transform.localScale = Vector3.zero;
                    StartCoroutine(GrowIn(spawned));
                }
            }

            Animating = false;
            onComplete?.Invoke();
        }

        // A coroutine stops when the object is hidden, which would leave Animating stuck and input dead.
        void OnDisable()
        {
            if (!Animating) return;
            StopAllCoroutines();
            Animating = false;
            if (tracked != null) SyncFrom(tracked);
        }

        static IEnumerator GrowIn(TileView tile)
        {
            float elapsed = 0f;
            while (elapsed < GrowInDuration && tile != null)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / GrowInDuration);
                tile.transform.localScale = Vector3.one * t;
                yield return null;
            }
            if (tile != null) tile.transform.localScale = Vector3.one;
        }

        TileView Take()
        {
            if (recycled.Count > 0)
            {
                TileView reused = recycled[recycled.Count - 1];
                recycled.RemoveAt(recycled.Count - 1);
                reused.gameObject.SetActive(true);
                reused.transform.localScale = Vector3.one;
                return reused;
            }

            return TileView.Create(tileLayer, cellSize);
        }

        void RecycleAll()
        {
            foreach (TileView tile in tiles.Values)
            {
                if (tile == null) continue;
                tile.gameObject.SetActive(false);
                recycled.Add(tile);
            }
            tiles.Clear();
        }

        public void Relayout(Board board)
        {
            Measure();
            SyncFrom(board);
        }

        Board tracked;
        float lastSide;

        // The fitter only settles the rect after layout passes and rotations; watching it beats predicting them.
        void LateUpdate()
        {
            if (tracked == null || Animating) return;

            float side = Mathf.Min(root.rect.width, root.rect.height);
            if (Mathf.Abs(side - lastSide) < 0.5f) return;

            lastSide = side;
            Relayout(tracked);
        }

        public void Track(Board board)
        {
            tracked = board;
            SyncFrom(board);
            lastSide = Mathf.Min(root.rect.width, root.rect.height);
        }
    }
}
