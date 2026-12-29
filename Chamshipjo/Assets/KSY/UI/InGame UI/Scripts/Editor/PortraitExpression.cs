using System;
using UnityEngine;

namespace KSY.InGame.Editor
{
    // Coordinates follow the midpoint of the original lash lines, measured from the top left.
    // Tilt is the vertical difference between the two eyes over a 40 px span.
    static class PortraitExpression
    {
        readonly struct Pose
        {
            public readonly int x, y, tilt, height;
            public Pose(int x, int y, int tilt, int height)
            {
                this.x = x;
                this.y = y;
                this.tilt = tilt;
                this.height = height;
            }
        }

        static readonly Pose[] Grip =
        {
            new(130,122,2,2), new(121,126,-2,4), new(114,131,-6,6),
            new(110,131,-10,7), new(110,128,-10,7), new(113,124,-8,7),
            new(118,120,-5,6), new(122,116,-2,4), new(128,112,0,2)
        };

        static readonly Pose[] Flinch =
        {
            new(128,119,-1,4), new(126,127,-3,6), new(124,132,-4,7),
            new(127,128,-3,7), new(128,118,0,6), new(128,110,3,6), new(127,110,3,5)
        };

        internal static void Animate(string name, Color32[] pixels)
        {
            int i = int.Parse(name.Substring(name.Length - 2));
            bool hurt = name.StartsWith("Collapse", StringComparison.Ordinal);
            Pose pose;
            if (name.StartsWith("TurnGrip", StringComparison.Ordinal) && i >= 6 && i <= 14)
                pose = Grip[i-6];
            else if (hurt && i >= 1 && i <= 7)
            {
                pose = Flinch[i-1];
                Frown(pixels, pose, i == 3 ? 2 : -1);
            }
            else return;

            DrawEye(pixels, pose, -1, hurt);
            DrawEye(pixels, pose, 1, hurt);
        }

        static void Frown(Color32[] pixels, Pose pose, int offset)
        {
            for (int u = -10; u <= 10; u++)
            {
                int index = (255-pose.y-17)*256 + pose.x + offset + u;
                var upper = pixels[index + 5*256];
                var lower = pixels[index - 4*256];
                for (int v = -4; v <= 2; v++)
                {
                    bool line = Math.Abs(u) <= 7 && Math.Abs(v + 2 - u*u/16.0) < .95;
                    pixels[index-v*256] = line ? new Color32(100,34,18,255)
                        : Color32.Lerp(upper, lower, (v+5)/9f);
                }
            }
        }

        static void DrawEye(Color32[] pixels, Pose p, int side, bool hurt)
        {
            double slope = p.tilt / 40.0;
            double cos = 1 / Math.Sqrt(1 + slope * slope);
            double sin = slope * cos;
            for (int x = p.x + side*20 - 17; x <= p.x + side*20 + 17; x++)
            {
                int centerY = p.y + (int)Math.Round((x-p.x)*slope);
                int index = (255-centerY)*256+x;
                // Sample intact skin on either side of the lash before drawing the new crease.
                var above = pixels[index+8*256];
                var below = pixels[index-5*256];
                for (int dy = -10; dy <= 5; dy++)
                {
                    int y = centerY+dy;
                    double u = side*((x-p.x)*cos + (y-p.y)*sin) - 20;
                    double v = (x-p.x)*sin - (y-p.y)*cos;
                    if (u < -12 || u > 14) continue;
                    int k = index-dy*256;
                    var c = pixels[k];
                    if (c.a != 255 || c.r <= c.g) continue;

                    // An arched smile on the grip and an inward pinch on impact.
                    double distance = hurt
                        ? Math.Abs(Math.Abs(v-2) - (u+9)*p.height/19)
                        : Math.Abs(v - (1 + (p.height-1)*(1-u*u/121)));
                    bool stroke = u >= -10 && u <= 10 && distance < 1.55;
                    if (stroke) pixels[k] = new Color32(55,16,12,255);
                    else if (dy >= -6 && dy <= 3 && c.r < 112)
                        pixels[k] = Color32.Lerp(above, below, (dy+8)/13f);
                }
            }
        }
    }
}
