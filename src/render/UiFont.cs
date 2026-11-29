// Universe · render · our own smooth font for the 2D layer: every letter drawn by hand as strokes (straight lines and arcs of ellipses
// along the middle of the pen's line), in units where a capital stands 10 tall on the baseline (the small letters 7, the tails 3
// below). At start the strokes are baked into a distance atlas: for each letter a cell of 56 x 64 samples (four to a unit), each how
// far it is from the nearest stroke's middle; the card reads it filtered, and a pixel is ink where that distance is under half the
// pen's width, its edge smoothed over one pixel, so it is sharp at any size and one atlas gives every weight (light, regular, bold:
// only the pen's width differs). Widths, spacing and the pairs that sit closer (kerning) are kept here, so Measure is exactly what
// Text draws. All our own: no font file, no library.
using System;
using System.Collections.Generic;
using System.Globalization;

namespace Universe.Render
{
    /// <summary>The pen's weight: its line's width (one atlas, three pens).</summary>
    internal enum UiWeight { Light, Regular, Bold }

    internal static class UiFont
    {
        public const int CellW = 56, CellH = 64; public const float PerUnit = 4, Left = -1.5f, Top = 12;   // a cell: x from -1.5 to 12.5 units, y from 12 down to -4
        public const float UnitOfSize = 0.07f;                                                              // a unit as a share of the size (a capital: 0.7 of it)
        public const float BaselineOfSize = 0.8f, LineOfSize = 1.25f;
        private const float MaxDist = 3;
        /// <summary>Half the pen's width for each weight, in units.</summary>
        public static float HalfPen(UiWeight w) { return w == UiWeight.Light ? 0.42f : w == UiWeight.Bold ? 1.0f : 0.66f; }
        public static float ExtraAdvance(UiWeight w) { return w == UiWeight.Light ? -0.15f : w == UiWeight.Bold ? 0.5f : 0; }

        // each letter: its advance (units), then its strokes: "L x y x y ..." a line through the points, "E cx cy rx ry from to" an arc of an
        // ellipse from one angle to the other (degrees, 0 to the right, 90 up), ';' between strokes
        private static readonly string[] Defs =
        {
            "  3.5|",
            "A 8|L 0.8 0 4 10 7.2 0;L 2.1 3.4 5.9 3.4",
            "B 7.5|L 4 10 1 10 1 0 4.3 0;E 4 7.5 2.4 2.5 90 -90;L 1 5 4.3 5;E 4.3 2.5 2.6 2.5 90 -90",
            "C 8|E 4.6 5 3.6 5 42 318",
            "D 8.5|L 3 10 1 10 1 0 3 0;E 3 5 4.4 5 90 -90",
            "E 7|L 6 10 1 10 1 0 6 0;L 1 5 5.2 5",
            "F 6.6|L 6 10 1 10 1 0;L 1 5 5.2 5",
            "G 8.6|E 4.6 5 3.6 5 40 360;L 5.1 5 8.2 5",
            "H 8|L 1 0 1 10;L 7 0 7 10;L 1 5 7 5",
            "I 2|L 1 0 1 10",
            "J 6|L 5 10 5 3;E 3 3 2 3 0 -180",
            "K 7.4|L 1 0 1 10;L 6.6 10 1 3.8;L 3 6 6.8 0",
            "L 6|L 1 10 1 0 5.6 0",
            "M 10|L 1 0 1 10 5 2.2 9 10 9 0",
            "N 8|L 1 0 1 10 7 0 7 10",
            "O 9.2|E 4.6 5 3.6 5 0 360",
            "P 7.4|L 1 0 1 10 4 10;E 4 7.25 2.6 2.75 90 -90;L 4 4.5 1 4.5",
            "Q 9.2|E 4.6 5 3.6 5 0 360;L 5.6 2.2 8.2 -0.6",
            "R 7.6|L 1 0 1 10 4 10;E 4 7.25 2.6 2.75 90 -90;L 4 4.5 1 4.5;L 4.2 4.5 6.8 0",
            "S 7|E 3.5 7.5 2.5 2.5 30 270;E 3.5 2.5 2.6 2.5 90 -150",
            "T 8|L 0.6 10 7.4 10;L 4 10 4 0",
            "U 8|L 1 10 1 3.5;E 4 3.5 3 3.5 180 360;L 7 3.5 7 10",
            "V 8|L 0.6 10 4 0 7.4 10",
            "W 11|L 0.5 10 3 0 5.5 8 8 0 10.5 10",
            "X 7.6|L 1 10 6.6 0;L 6.6 10 1 0",
            "Y 8|L 0.6 10 4 5 7.4 10;L 4 5 4 0",
            "Z 7.2|L 1 10 6.2 10 1 0 6.2 0",
            "a 6.6|E 3.1 3.5 2.3 3.5 0 360;L 5.4 7 5.4 0",
            "b 6.6|L 1 10 1 0;E 3.5 3.5 2.5 3.5 0 360",
            "c 6|E 3.4 3.5 2.4 3.5 45 315",
            "d 6.6|E 3.1 3.5 2.5 3.5 0 360;L 5.6 10 5.6 0",
            "e 6.6|L 1 3.6 5.6 3.6;E 3.3 3.5 2.3 3.5 0 315",
            "f 4.6|L 1.8 0 1.8 7.8;E 3.4 7.8 1.6 2.2 180 50;L 0.4 7 4 7",
            "g 6.6|E 3.1 3.5 2.5 3.5 0 360;L 5.6 7 5.6 -1;E 3.1 -1 2.5 2 0 -160",
            "h 6.6|L 1 10 1 0;E 3.3 4.5 2.3 2.5 180 0;L 5.6 4.5 5.6 0",
            "i 2|L 1 0 1 7;L 1 9.3 1 9.4",
            "j 3|L 2 7 2 -1.5;E 0.4 -1.5 1.6 1.5 0 -120;L 2 9.3 2 9.4",
            "k 6|L 1 10 1 0;L 5.2 7 1 2.6;L 2.7 4.3 5.4 0",
            "l 2|L 1 10 1 0",
            "m 9.6|L 1 0 1 7;E 2.95 5 1.95 2 180 0;L 4.9 5 4.9 0;E 6.8 5 1.9 2 180 0;L 8.7 5 8.7 0",
            "n 6.6|L 1 0 1 7;E 3.3 4.5 2.3 2.5 180 0;L 5.6 4.5 5.6 0",
            "o 6.6|E 3.3 3.5 2.3 3.5 0 360",
            "p 6.6|L 1 7 1 -3;E 3.5 3.5 2.5 3.5 0 360",
            "q 6.6|E 3.1 3.5 2.5 3.5 0 360;L 5.6 7 5.6 -3",
            "r 4.6|L 1 0 1 7;E 3.1 4.5 2.1 2.5 180 70",
            "s 5.6|E 2.8 5.25 1.9 1.75 25 270;E 2.8 1.75 2 1.75 90 -150",
            "t 4.6|L 1.8 9 1.8 1.5;E 3.3 1.5 1.5 1.5 180 300;L 0.4 7 4 7",
            "u 6.6|L 1 7 1 2.5;E 3.3 2.5 2.3 2.5 180 360;L 5.6 7 5.6 0",
            "v 6|L 0.5 7 3 0 5.5 7",
            "w 9|L 0.5 7 2.5 0 4.5 5.6 6.5 0 8.5 7",
            "x 6|L 1 7 5 0;L 5 7 1 0",
            "y 6|L 0.5 7 3 0;L 5.5 7 2 -3",
            "z 5.6|L 1 7 4.6 7 1 0 4.6 0",
            "0 7|E 3.5 5 2.5 5 0 360",
            "1 7|L 1.6 8 4.1 10 4.1 0",
            "2 7|E 3.5 7.4 2.5 2.6 160 -40;L 5.42 5.73 1 0 6.1 0",
            "3 7|E 3.4 7.6 2.3 2.4 150 -90;E 3.4 2.6 2.6 2.6 90 -150",
            "4 7|L 5 0 5 10 0.8 3 6.4 3",
            "5 7|L 6 10 1.6 10 1.3 5.6;E 3.5 3.2 2.6 3.2 125 -150",
            "6 7|E 3.5 3 2.5 3 0 360;E 5 3 4 7 180 70",
            "7 7|L 1 10 6.1 10 2.6 0",
            "8 7|E 3.5 7.6 2.2 2.4 0 360;E 3.5 2.6 2.6 2.6 0 360",
            "9 7|E 3.5 7 2.5 3 0 360;E 2 7 3.5 7 0 -110",
            ". 2.4|L 1.2 0.25 1.2 0.35",
            ", 2.4|L 1.4 0.5 0.7 -1.8",
            ": 2.4|L 1.2 0.25 1.2 0.35;L 1.2 6 1.2 6.1",
            "; 2.4|L 1.4 0.5 0.7 -1.8;L 1.2 6 1.2 6.1",
            "! 2.4|L 1.2 10 1.2 3;L 1.2 0.25 1.2 0.35",
            "? 6|E 3 7.6 2.1 2.4 160 -60;L 4.05 5.52 3 4.2 3 2.8;L 3 0.25 3 0.35",
            "' 2|L 1 10 1 7.4",
            "\" 3.6|L 1 10 1 7.4;L 2.6 10 2.6 7.4",
            "- 5|L 1 4 4 4",
            "+ 6.6|L 1 4 5.6 4;L 3.3 1.7 3.3 6.3",
            "= 6.6|L 1 2.8 5.6 2.8;L 1 5.2 5.6 5.2",
            "_ 7|L 0 -1.6 7 -1.6",
            "/ 5|L 0.5 -1 4.5 11",
            "\\ 5|L 0.5 11 4.5 -1",
            "| 2.4|L 1.2 11 1.2 -2.5",
            "( 3.8|E 4.2 4.5 3 6.6 117 243",
            ") 3.8|E -0.4 4.5 3 6.6 63 -63",
            "[ 3.8|L 3 11 1 11 1 -2.2 3 -2.2",
            "] 3.8|L 0.8 11 2.8 11 2.8 -2.2 0.8 -2.2",
            "{ 4.2|L 3.6 11 2.9 11 2.1 10.2 2.1 5.4 1 4.4 2.1 3.4 2.1 -1.4 2.9 -2.2 3.6 -2.2",
            "} 4.2|L 0.6 11 1.3 11 2.1 10.2 2.1 5.4 3.2 4.4 2.1 3.4 2.1 -1.4 1.3 -2.2 0.6 -2.2",
            "< 6|L 5 7.5 1 4.5 5 1.5",
            "> 6|L 1 7.5 5 4.5 1 1.5",
            "* 5.6|L 2.8 10 2.8 5.2;L 0.7 8.8 4.9 6.4;L 4.9 8.8 0.7 6.4",
            "# 8|L 2.9 10 2.1 0;L 6.1 10 5.3 0;L 1 6.6 7.3 6.6;L 0.7 3.4 7 3.4",
            "% 9|E 2.3 8 1.5 2 0 360;E 6.7 2 1.5 2 0 360;L 7.4 10 1.6 0",
            "& 8.4|E 3.3 8.2 1.8 1.8 -50 230;L 2.14 6.82 7.4 0;L 4.46 6.82 1.5 3.6;E 3.6 2.4 2.4 2.4 150 340;L 5.85 1.58 7 3.4",
            "@ 10.6|E 5.3 4.6 1.8 2 0 360;L 7.1 6.6 7.1 3;E 8.1 3 1 1.2 180 360;E 5.3 4.6 4.1 5 -5 330",
            "$ 7|E 3.5 7.5 2.5 2.5 30 270;E 3.5 2.5 2.6 2.5 90 -150;L 3.5 11 3.5 -1",
            "^ 6|L 1 7 3 10 5 7",
            "~ 7.4|E 2.3 4.2 1.3 1 180 0;E 4.9 4.2 1.3 1 180 360",
            "` 3|L 1 10 2 8.5",
            "\u00b0 4|E 2 8.5 1.3 1.3 0 360",
            "\u00b5 6.6|L 1 7 1 -3;E 3.3 2.5 2.3 2.5 180 360;L 5.6 7 5.6 0",
            "\u00d7 6|L 1 6 5 2;L 5 6 1 2",
            "\u2192 8|L 0.6 4.5 7 4.5;L 4.5 7 7 4.5 4.5 2",
            "\u2190 8|L 7.4 4.5 1 4.5;L 3.5 7 1 4.5 3.5 2",
            "\u2191 6|L 3 0 3 9.5;L 0.6 7 3 9.5 5.4 7",
            "\u2193 6|L 3 10 3 0.5;L 0.6 3 3 0.5 5.4 3",
            "\u2022 4|E 2 4.5 0.6 0.6 0 360",
            "\u2026 8|L 1.2 0.25 1.2 0.35;L 4 0.25 4 0.35;L 6.8 0.25 6.8 0.35",
            "\u00a9 10|E 5 5 4 5 0 360;E 5.3 5 1.8 2.4 45 315",
            "\u2014 9|L 0.6 4 8.4 4",
            "\u2013 6|L 0.6 4 5.4 4",
            "\u00b7 2.4|L 1.2 4.5 1.2 4.6",
            "\u2500 9|L 0 4 9 4",
            "\u203a 4|L 1 7 3 4.5 1 2",
            "\u2039 4|L 3 7 1 4.5 3 2",
            "\u00bb 6|L 1 7 3 4.5 1 2;L 3.2 7 5.2 4.5 3.2 2",
            "\u00ab 6|L 3 7 1 4.5 3 2;L 5.2 7 3.2 4.5 5.2 2",
            "\u00b3 4.5|E 2.2 9 1.3 1 150 -90;E 2.2 7.1 1.4 1 90 -150",
            "\u00b2 4.5|E 2.2 9 1.3 1 160 -40;L 3.2 8.36 1 6 3.6 6",
            "\u00b9 3.5|L 0.8 9.2 2 10 2 6",
            "\u00b1 6.6|L 1 5.4 5.6 5.4;L 3.3 3.1 3.3 7.7;L 1 0.8 5.6 0.8",
            "\u2248 7.4|E 2.3 5.4 1.3 1 180 0;E 4.9 5.4 1.3 1 180 360;E 2.3 2.8 1.3 1 180 0;E 4.9 2.8 1.3 1 180 360",
            "\u2260 6.6|L 1 2.8 5.6 2.8;L 1 5.2 5.6 5.2;L 4.6 7 2 1",
            "\u2264 6|L 5 8 1 5.5 5 3;L 1 1 5 1",
            "\u2265 6|L 1 8 5 5.5 1 3;L 1 1 5 1",
            "\u2018 2.4|L 1.5 10 0.9 7.6",
            "\u2019 2.4|L 1.5 10 0.9 7.6",
            "\u201c 3.8|L 1.5 10 0.9 7.6;L 3 10 2.4 7.6",
            "\u201d 3.8|L 1.5 10 0.9 7.6;L 3 10 2.4 7.6",
            "\u2212 6.6|L 1 4 5.6 4",
            "\u221e 10|E 3 4 2 2 0 360;E 7 4 2 2 0 360",
            "\u2032 2|L 1.4 10 0.8 7.4",
            "\u2033 3.6|L 1.4 10 0.8 7.4;L 3 10 2.4 7.4",
            "\u00bd 9|L 0.8 9.2 2 10 2 6;L 7.4 10 1.6 0;E 6.6 3 1.3 1 160 -40;L 7.6 2.36 5.4 0 8 0",
            "\u00bc 9|L 0.8 9.2 2 10 2 6;L 7.4 10 1.6 0;L 7.4 0 7.4 4 5 1.2 8.4 1.2",
            // the icons (each in a box 10 across, from 0 to 10 and -0.5 to 9.5 up), kept as letters of their own past the letters' codes
            "\ue000 10|E 5 1.6 1.6 1.6 0 360;L 4.2 2.9 4.2 8.5;L 5.8 2.9 5.8 8.5;E 5 8.5 0.8 0.8 0 180;L 6.9 7.2 8 7.2;L 6.9 5.7 8 5.7;L 6.9 4.2 8 4.2",
            "\ue001 10|L 0.5 3.2 3.5 8 5.5 5 6.5 6.4 9.5 3.2;E 1.75 1 1.25 0.8 180 360;E 4.25 1 1.25 0.8 180 0;E 6.75 1 1.25 0.8 180 360;E 9.25 1 1.25 0.8 180 270",
            "\ue002 10|L 4 9 4 6 1.5 0.5 8.5 0.5 6 6 6 9;L 3.4 9 6.6 9;L 2.5 3 7.5 3;E 4.4 1.8 0.35 0.35 0 360;E 6 2.1 0.45 0.45 0 360",
            "\ue003 10|L 1 0.5 2 5 5 8 9 9 8 5 5 2 1 0.5;L 1 0.5 6.5 6.5;L 4 3.5 4 5.4;L 5.5 5 7.2 5",
            "\ue004 10|L 3 0 7 3 3 6 7 9;L 7 0 3 3 7 6 3 9;L 4 0.75 6 0.75;L 4 2.25 6 2.25;L 4 3.75 6 3.75;L 4 5.25 6 5.25;L 4 6.75 6 6.75;L 4 8.25 6 8.25",
            "\ue005 10|L 0.5 0 9.5 0;L 1.5 0 1.5 5 4 5 4 0;L 4 0 4 8 6.5 8 6.5 0;L 6.5 3.5 8.5 3.5 8.5 0;L 2.4 3.5 3.1 3.5;L 2.4 2 3.1 2;L 4.9 6.5 5.6 6.5;L 4.9 5 5.6 5;L 4.9 3.5 5.6 3.5",
            "\ue006 10|E 5 4.5 2.6 2.6 0 360;E 5 4.5 4.6 1.4 165 375;L 8.6 8.2 8.6 9.2;L 8.1 8.7 9.1 8.7;L 1.3 8.5 1.3 8.6",
            "\ue007 10|L 1 7 9 7;L 1 4.5 9 4.5;L 1 2 9 2;E 3 7 0.8 0.8 0 360;E 7 4.5 0.8 0.8 0 360;E 4.5 2 0.8 0.8 0 360",
            "\ue008 10|E 5.5 4.5 4 4 -30 160;E 5.5 3.3 2.6 2.4 -10 160;L 4.5 2.6 1.2 -0.5",
            "\ue009 10|L 6 9.5 2.5 4 5.5 4 4 -0.5 7.5 5.5 4.5 5.5 6 9.5",
            "\ue00a 10|L 1.5 0 6 6;L 4.5 8 8 4.5 9 5.5 5.5 9 4.5 8",
            "\ue00b 10|L 2.5 2 7.5 2 7.5 7 2.5 7 2.5 2;L 4 2 4 0.5;L 6 2 6 0.5;L 4 7 4 8.5;L 6 7 6 8.5;L 2.5 3.5 1 3.5;L 2.5 5.5 1 5.5;L 7.5 3.5 9 3.5;L 7.5 5.5 9 5.5;E 5 4.5 1 1 0 360",
            "\ue00c 10|L 1.2 0 8.5 8.8;L 8.8 0 1.5 8.8;L 0.6 1.9 2.9 -0.3;L 7.1 -0.3 9.4 1.9",
            "\ue00d 10|L 1.5 4.5 1.5 8.5 8.5 8.5 8.5 4.5;E 5 4.5 3.5 4.5 0 -180;L 5 8.5 5 0",
            "\ue00e 10|L 1 7.5 9 7.5;L 1 4.5 9 4.5;L 1 1.5 9 1.5",
            "\ue00f 10|L 5 1 5 8.5;L 5 8.5 1 9 1 1.5 5 1 9 1.5 9 9 5 8.5;L 2.2 6.6 3.9 6.4;L 2.2 4.6 3.9 4.4;L 6.1 6.4 7.8 6.6;L 6.1 4.4 7.8 4.6",
            "\ue010 10|L 2 9 6.5 9 8 7.5 8 0 2 0 2 9;L 6.5 9 6.5 7.5 8 7.5;L 3.5 6 6.5 6;L 3.5 4.2 6.5 4.2;L 3.5 2.4 5.5 2.4",
            "\ue011 10|E 5 4.5 4 4 0 360;E 5 4.5 1.7 4 0 360;L 1 4.5 9 4.5;L 1.8 2.3 8.2 2.3;L 1.8 6.7 8.2 6.7",
            "\ue012 10|E 5 4.5 2.6 2.6 0 360;E 5 4.5 1 1 0 360;L 5 7.1 5 8.6;L 5 1.9 5 0.4;L 7.6 4.5 9.1 4.5;L 2.4 4.5 0.9 4.5;L 6.84 6.34 7.9 7.4;L 3.16 2.66 2.1 1.6;L 6.84 2.66 7.9 1.6;L 3.16 6.34 2.1 7.4",
            "\ue013 10|L 0.5 1 9.5 1 9.5 3.5 0.5 3.5 0.5 1;L 3.5 1 3.5 3.5;L 6.5 1 6.5 3.5;L 0.5 6 9.5 6 9.5 8.5 0.5 8.5 0.5 6;L 3.5 6 3.5 8.5;L 6.5 6 6.5 8.5",
            "\ue014 10|L 0.5 3.4 9.5 3.4 9.5 5.6 0.5 5.6 0.5 3.4;L 2.75 3.4 2.75 5.6;L 5 3.4 5 5.6;L 7.25 3.4 7.25 5.6",
            "\ue015 10|L 0.8 0 9.2 0;L 2 0.8 2 4;L 4.3 0.8 4.3 7;L 6.6 0.8 6.6 5.5;L 8.9 0.8 8.9 9",
            "\ue016 10|L 1.5 1 8.5 8;L 8.5 1 1.5 8",
            "\ue017 10|L 2 0 8 0 8 5 2 5 2 0;E 5 5 2.2 2.8 0 180;L 5 2.9 5 1.4",
        };
        // the pairs that sit closer together (units), as a type designer would set them
        private static readonly string Kern = "AV-1 AW-0.8 AY-1 AT-0.9 Av-0.5 Aw-0.4 Ay-0.5 TA-0.9 Ta-1 Te-1 To-1 Tr-0.7 Tu-0.7 Ty-0.7 T.-1.2 T,-1.2 VA-1 Va-0.7 Ve-0.7 Vo-0.7 V.-1 V,-1 WA-0.8 Wa-0.5 We-0.5 Wo-0.5 W.-0.8 YA-1 Ya-0.8 Ye-0.8 Yo-0.8 Y.-1.1 Y,-1.1 LT-1 LV-1 LW-0.8 LY-1 Ly-0.5 P.-1.2 P,-1.2 PA-0.8 F.-1 F,-1 FA-0.7 r.-0.7 r,-0.7 y.-0.6 y,-0.6 v.-0.6 v,-0.6 w.-0.5 w,-0.5 ff-0.4 rv-0.2 ry-0.2";

        private static Dictionary<char, int> _slot; private static float[] _adv; private static List<float[]>[] _segs; private static Dictionary<int, float> _kern;
        /// <summary>How many letters the atlas holds.</summary>
        public static int Count { get { Load(); return _adv.Length; } }

        private static void Load()
        {
            if (_slot != null) return;
            var slot = new Dictionary<char, int>(); var adv = new List<float>(); var segs = new List<List<float[]>>();
            foreach (var d in Defs)
            {
                char ch = d[0]; int bar = d.IndexOf('|', 1); float a = float.Parse(d.Substring(2, bar - 2), CultureInfo.InvariantCulture);
                var list = new List<float[]>();
                foreach (var part in d.Substring(bar + 1).Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    var t = part.Trim().Split(' '); var n = new float[t.Length - 1]; for (int i = 1; i < t.Length; i++) n[i - 1] = float.Parse(t[i], CultureInfo.InvariantCulture);
                    if (t[0] == "L") for (int i = 0; i + 3 < n.Length; i += 2) list.Add(new[] { n[i], n[i + 1], n[i + 2], n[i + 3] });
                    else if (t[0] == "E")
                    {
                        // an arc as short straight pieces (one every five degrees at the most)
                        double cx = n[0], cy = n[1], rx = n[2], ry = n[3], a0 = n[4] * Math.PI / 180, a1 = n[5] * Math.PI / 180; int k = Math.Max(4, (int)Math.Ceiling(Math.Abs(a1 - a0) / (5 * Math.PI / 180)));
                        for (int i = 0; i < k; i++)
                        {
                            double u0 = a0 + (a1 - a0) * i / k, u1 = a0 + (a1 - a0) * (i + 1) / k;
                            list.Add(new[] { (float)(cx + rx * Math.Cos(u0)), (float)(cy + ry * Math.Sin(u0)), (float)(cx + rx * Math.Cos(u1)), (float)(cy + ry * Math.Sin(u1)) });
                        }
                    }
                }
                slot[ch] = adv.Count; adv.Add(a); segs.Add(list);
            }
            var kern = new Dictionary<int, float>();
            foreach (var k in Kern.Split(' ')) kern[(k[0] << 16) | k[1]] = float.Parse(k.Substring(2), CultureInfo.InvariantCulture);
            _adv = adv.ToArray(); _segs = segs.ToArray(); _kern = kern; _slot = slot;
        }

        /// <summary>The icons' names, in the order of their codes (the first U+E000).</summary>
        public static readonly string[] IconNames = { "heat-cold-weather", "land-and-sea", "air-and-chemistry", "life-nudges", "gene-powers", "civilization-nudges", "space-powers", "management", "reap", "power", "making", "minds", "war", "sides", "menu", "journal", "codex", "wiki", "settings", "toolbars", "strip", "stats", "close", "lock" };
        /// <summary>An icon's place in the atlas by its name (-1: none).</summary>
        public static int IconSlot(string name) { int i = Array.IndexOf(IconNames, name); if (i < 0) return -1; Load(); int s; return _slot.TryGetValue((char)(0xE000 + i), out s) ? s : -1; }
        /// <summary>The letter's place in the atlas (-1: none: drawn as a space of its own width).</summary>
        public static int Slot(char c) { Load(); int s; if (_slot.TryGetValue(c, out s)) return s; if (char.IsLetter(c)) { char b = RemoveMark(c); if (b != c && _slot.TryGetValue(b, out s)) return s; } return _slot.TryGetValue('?', out s) ? s : -1; }
        private static char RemoveMark(char c) { string n = c.ToString().Normalize(System.Text.NormalizationForm.FormD); return n.Length > 0 ? n[0] : c; }
        public static float Advance(char c) { Load(); if (c == ' ') return _adv[_slot[' ']]; int s = Slot(c); return s >= 0 ? _adv[s] : 3.5f; }
        public static float KernOf(char a, char b) { Load(); float k; return _kern.TryGetValue((a << 16) | b, out k) ? k : 0; }

        /// <summary>The atlas: for each letter a cell of 56 x 64 distances (units, from its top row down), letter after letter.</summary>
        public static float[] Bake()
        {
            Load(); int n = _adv.Length; var f = new float[n * CellW * CellH];
            System.Threading.Tasks.Parallel.For(0, n, s =>
            {
                var sg = _segs[s]; int at = s * CellW * CellH;
                for (int row = 0; row < CellH; row++)
                {
                    float y = Top - (row + 0.5f) / PerUnit;
                    for (int col = 0; col < CellW; col++)
                    {
                        float x = Left + (col + 0.5f) / PerUnit, best = MaxDist * MaxDist;
                        for (int i = 0; i < sg.Count; i++)
                        {
                            var q = sg[i]; float dx = q[2] - q[0], dy = q[3] - q[1], l2 = dx * dx + dy * dy, t = l2 > 0 ? Math.Max(0, Math.Min(1, ((x - q[0]) * dx + (y - q[1]) * dy) / l2)) : 0;
                            float ex = x - q[0] - dx * t, ey = y - q[1] - dy * t, d2 = ex * ex + ey * ey; if (d2 < best) best = d2;
                        }
                        f[at + row * CellW + col] = (float)Math.Sqrt(best);
                    }
                }
            });
            return f;
        }
    }
}
