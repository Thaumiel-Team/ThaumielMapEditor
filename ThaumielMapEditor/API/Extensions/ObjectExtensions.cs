// -----------------------------------------------------------------------
// <copyright file="ObjectExtensions.cs" company="Thaumiel Team">
// Copyright (c) Thaumiel Team. All rights reserved.
// Licensed under the GNU Lesser General Public License v3.0 (LGPL-3.0).
// </copyright>
// -----------------------------------------------------------------------

using System.Linq;
using UnityEngine;

namespace ThaumielMapEditor.API.Extensions
{
    public static class ObjectExtensions
    {
        public static string PrintComponentTree(this GameObject obj, int maxLevel = -1) =>
            "\n" + obj.DeepLayersPrint(0, maxLevel);

        private static string DeepLayersPrint(this GameObject obj, int level, int maxLevel)
        {
            if (level == maxLevel)
                return string.Empty;

            string text = string.Empty;
            Component[] components = obj.GetComponents(typeof(Component));

            foreach (Component arg in components)
            {
                text += string.Format("{0}{1}\n", string.Join(" ", Enumerable.Repeat("\t", level)), arg);
            }

            for (int j = 0; j < obj.transform.childCount; j++)
            {
                Transform child = obj.transform.GetChild(j);
                text += string.Format("{0}{1}\n", string.Join(" ", Enumerable.Repeat("\t", level)), child);
                text += ((Component)child).gameObject.DeepLayersPrint(level + 1, maxLevel);
            }

            return text;
        }
    }
}