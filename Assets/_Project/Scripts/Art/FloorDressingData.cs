using System.Collections.Generic;
using UnityEngine;
using Serializable = System.SerializableAttribute;

namespace Game.Art
{
    /// <summary>
    /// One floor's room set and landmark (S8 item 9, docs/script-v2.md "Maps and landmarks"). The room layouts are the
    /// level's; this is what fills them on this floor: props along the walls, small things on the open floor, flat decals
    /// (cracks, puddles, stitched tiles), sprites drawn over the obstacle blocks (cars, crates, ruins), a tint for the
    /// floor and walls, and one landmark room built from fixed pieces. RoomDressing places it all at runtime (decoration
    /// only: nothing here has a collider, so the rooms play exactly as before).
    /// Data/Art/Dressing/Dressing_L{level}-{floor}.asset, made create-only by FloorDressingBuilder.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Floor Dressing", fileName = "Dressing_")]
    public class FloorDressingData : ScriptableObject
    {
        public enum Where
        {
            /// <summary>The floor's first room (start or landing, or the boss floor's antechamber).</summary>
            StartRoom,
            /// <summary>The floor's last room (exit room or boss room).</summary>
            EndRoom,
            /// <summary>The room 4472's note is in on this floor.</summary>
            NoteRoom,
            None,
        }

        [Serializable]
        public class Prop
        {
            public string name;
            public Sprite sprite;
            public Color tint = Color.white;
            [Min(0.1f)] public float scale = 1f;
            [Min(1)] public int weight = 1;
            [Tooltip("A small coloured light on it (neon signs, fires, screens).")]
            public bool light;
            [Tooltip("Flip it at random.")]
            public bool flip = true;
            [Tooltip("Idle motion (look pass 3): a flame flickers, a neon sign buzzes, a word bobs on the water.")]
            public IdleMotion.Kind motion;
        }

        [Serializable]
        public class Piece
        {
            public string name;
            public Sprite sprite;
            public Color tint = Color.white;
            [Tooltip("Room-local position (the room's centre is 0, 0; for a NoteRoom landmark: from the note).")]
            public Vector2 position;
            public Vector2 scale = Vector2.one;
            [Tooltip("Flat on the floor (under props), like a decal.")]
            public bool flat;
            public bool light;
            [Tooltip("Look pass 3: drawn this much higher on screen, never mirrored or flipped with the rows (a crown on a throne, " +
                     "a flame on a brazier stay on top when a group stands on the north wall or a hall is mirrored).")]
            public float lift;
            [Tooltip("Radius of its light (0 = the default): a fire's or a brazier's warm pool is bigger (look pass 3).")]
            [Min(0f)] public float lightRadius;
            [Tooltip("Drawn over pieces with a lower number (an icon inside a frame).")]
            [Range(0, 1)] public int order;
            [Tooltip("Idle motion (look pass 3): a flame flickers, a neon sign buzzes, a ring spreads over the water.")]
            public IdleMotion.Kind motion;
        }

        /// <summary>Look pass 2: a few pieces placed together (a campfire camp, a food stall, a row of parked cars).</summary>
        [Serializable]
        public class Group
        {
            public string name;
            [Min(1)] public int weight = 1;
            [Tooltip("Against the north or south wall (a row of pieces along it; y offsets point away from the wall) instead of in the open.")]
            public bool alongWall;
            [Tooltip("Positions from the group's centre.")]
            public List<Piece> pieces = new List<Piece>();
            [Tooltip("S15: every floor shows it at least once (Arasnacka Tower's company sign): the first room with space for it " +
                     "gets it before any random pick.")]
            public bool everyFloor;
        }

        [Header("Which floor")]
        [Min(1)] public int level = 1;
        [Min(1)] public int floor = 1;
        [Tooltip("What the place is modelled on (docs only).")]
        public string place;

        [Header("Room set")]
        [Tooltip("Against the walls: machines, shelves, stalls, banners.")]
        public List<Prop> wallProps = new List<Prop>();
        [Tooltip("Small things in the open (never big enough to look like cover).")]
        public List<Prop> floorProps = new List<Prop>();
        [Tooltip("Flat on the floor, snapped to the tiles: cracks, puddles, other tiles.")]
        public List<Prop> decals = new List<Prop>();
        [Tooltip("Drawn over the rooms' obstacle blocks, which already block movement and shots.")]
        public List<Prop> cover = new List<Prop>();
        [Tooltip("Per 100 floor tiles.")] [Min(0f)] public float wallPropsPer100 = 5f;
        [Min(0f)] public float floorPropsPer100 = 2f;
        [Min(0f)] public float decalsPer100 = 6f;
        [Tooltip("Share of obstacle tiles that get a cover sprite.")]
        [Range(0f, 1f)] public float coverShare = 0.6f;
        [Tooltip("No room ends up with fewer pieces than this (props + decals + cover).")]
        [Min(0)] public int minPerRoom = 6;
        [Tooltip("A solid square in this colour under each cover sprite, so the obstacle reads as one thing (not the wall tile's pattern through the sprite's gaps). Clear = none.")]
        public Color coverBacking = Color.clear;
        [Tooltip("Groups placed together (look pass 2).")]
        public List<Group> groups = new List<Group>();
        [Tooltip("Groups per room on average (the fraction is a chance of one more).")]
        [Min(0f)] public float groupsPerRoom;

        [Header("Tiles")]
        [Tooltip("Multiplies the floor tiles' colour on this floor (only when there is no Floor Base below).")]
        public Color floorTint = Color.white;
        public Color wallTint = Color.white;

        [Header("Calm floor (look pass 2)")]
        [Tooltip("The plain tile every floor cell is redrawn with at runtime (a solid cell). Empty = keep the level's own floor tiles.")]
        public Sprite floorBase;
        [Tooltip("The floor's colour: dark and plain (about a third of the walls' brightness), so props, notes, pickups and enemies stand out. The Core is the exception: off-white under dark line art.")]
        public Color floorColor = new Color(0.15f, 0.15f, 0.18f);
        [Tooltip("Sparse marks drawn on a few cells instead of the plain tile (speckles, pebbles, grass tufts), over the floor's colour.")]
        public List<Prop> floorVariants = new List<Prop>();
        [Tooltip("Share of floor cells that get a variant.")]
        [Range(0f, 0.3f)] public float variantShare = 0.1f;
        [Tooltip("Every other cell in this colour (a subtle marble checker). Clear = none.")]
        public Color checkerColor = Color.clear;
        [Tooltip("Training Set: the east part of each room is another game's floor, in this colour. Clear = none.")]
        public Color stitchColor = Color.clear;
        [Tooltip("The column where the two floors are stitched together.")]
        public Sprite seamSprite;
        public Color seamColor = Color.white;

        [Tooltip("Which FloorDressingBuilder pass made this asset (an older one is rebuilt once).")]
        public int builderVersion;

        [Header("Landmark room")]
        public Where landmarkRoom = Where.None;
        [Tooltip("What the landmark is (shown in the smoke log).")]
        public string landmarkName;
        public List<Piece> landmark = new List<Piece>();
        [Tooltip("The landmark room gets no random props, only its pieces (and decals).")]
        public bool landmarkOnly = true;
        [Tooltip("Look pass 3: the landmark is laid out for a way in from the north (Godrick's throne at the far, south end); " +
                 "when the room's way in is from the south it is mirrored, so the throne always faces whoever walks in.")]
        public bool landmarkFacesEntrance;
        [Tooltip("Room-local point the landmark screenshot centres on (mirrored with the landmark): the throne and its dais " +
                 "in a hall too big for one screen.")]
        public Vector2 landmarkFocus;

        [Header("Alarm lights")]
        [Tooltip("Pulsing lights in every combat room (Konbini Plaza after the heist goes wrong). Clear = none.")]
        public Color alarmColor = Color.clear;
        [Tooltip("Drawn where each alarm light is, pulsing with it (so the alarm reads as a lamp, not just red light).")]
        public Sprite alarmSprite;
        [Min(0f)] public float alarmPulseSpeed = 2.5f;
    }
}
