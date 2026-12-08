using System.Globalization;
using TMPro;
using UnityEngine;

namespace IncreGame
{
    public static class GameUtils
    {
        public static int SortingOrderFromY(float y) => -Mathf.RoundToInt(y * 100);
        public static int SortingOrderFromMinY(SpriteRenderer s) => SortingOrderFromY(s.bounds.min.y);

        public static string AddCoinIcon(string originText) => "<sprite name=\"coin\"> " + originText;
        public static string AddCoinIcon(string originText, Color iconColor)
        {
            return $"<color=#{UnityEngine.ColorUtility.ToHtmlStringRGBA(iconColor)}><sprite name=\"coin\" tint=1></color> {originText}";
        }

        /// <summary>  int to 1,000,000 </summary>
        public static string IntToSting(int number)
        {
            return number.ToString("N0", CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// flaot to 1,000,000
        /// </summary>
        public static string FlaotToSting(int number)
        {
            return number.ToString("N2", CultureInfo.InvariantCulture);
        }


        //static readonly char[] _buffer = new char[16];// Максимум для int: "-2,147,483,648" = 14 символов
        ///// <summary>  int to 1,000,000 </summary>
        //public static void IntToSting(TMP_Text textComponent, int number)
        //{
        //    if (number == 0)
        //    {
        //        _buffer[0] = '0';
        //        textComponent.SetCharArray(_buffer, 0, 1);
        //        return;
        //    }

        //    bool isNegative = number < 0;
        //    // Используем long, чтобы избежать переполнения при int.MinValue
        //    long n = isNegative ? -(long)number : number;

        //    int index = _buffer.Length;
        //    int digitCount = 0;

        //    // Заполняем буфер с конца к началу
        //    while (n > 0)
        //    {
        //        if (digitCount > 0 && digitCount % 3 == 0)
        //        {
        //            _buffer[--index] = ',';
        //        }

        //        _buffer[--index] = (char)('0' + (n % 10));
        //        n /= 10;
        //        digitCount++;
        //    }

        //    if (isNegative)
        //    {
        //        _buffer[--index] = '-';
        //    }

        //    int length = _buffer.Length - index;
        //    textComponent.SetCharArray(_buffer, index, length);
        //}

        public static void IntToSting(this TMP_Text text, int number)
        {
            if (number < 1000)
            {
                text.SetText("{0}", number);
            }
            else if (number < 1_000_000)
            {
                text.SetText("{0},{1:000}", number / 1000, number % 1000);
            }
            else if (number < 1_000_000_000)
            {
                text.SetText("{0},{1:000},{2:000}",
                    number / 1_000_000,
                    (number / 1000) % 1000,
                    number % 1000);
            }
            else
            {
                text.SetText("{0},{1:000},{2:000},{3:000}",
                    number / 1_000_000_000,
                    (number / 1_000_000) % 1000,
                    (number / 1000) % 1000,
                    number % 1000);
            }
        }
    }
}
