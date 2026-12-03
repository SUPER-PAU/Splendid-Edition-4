using System;
using System.Collections.Generic;

public static class ListExtensions
{
    public static void Shuffle<T>(this IList<T> list)
    {
        Random random = new Random(); // Use Random.Shared in .NET 6+
        int count = list.Count;
        for (int i = 0; i < count - 1; i++)
        {
            int r = random.Next(i, count);
            // Swap elements
            (list[r], list[i]) = (list[i], list[r]); 
        }
    }
}