using System;
using System.IO;
using System.Text.RegularExpressions;
using System.Collections.Generic;

namespace AutomataLab
{
    public enum State
    {
        Start,
        Underscore,
        Digits,
        FirstHash,
        SecondChar,
        Letters,
        End,
        Invalid
    }

    public enum TokenCategory
    {
        Underscore,
        Digit,
        Hash,
        Ampersand,
        Letter,
        Percent,
        Unknown
    }

    class Program
    {
        static void Main(string[] args)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;

            SetupDemoFiles();

            Console.WriteLine("=== ЗАВДАННЯ ПЕРШОГО РІВНЯ (Пошук через Regex) ===");
            
            string patternLvl1 = @"^%\d+(##|#%)[A-Z]*%$";
            Regex regexLvl1 = new Regex(patternLvl1);

            string fileLvl1 = "words_lvl1.txt";
            Console.WriteLine($"Читання слів з файлу '{fileLvl1}':");

            using (StreamReader reader = new StreamReader(fileLvl1))
            {
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    string word = line.Trim();
                    if (regexLvl1.IsMatch(word))
                    {
                        Console.WriteLine($" -> Знайдено співпадіння: {word}");
                    }
                }
            }


            Console.WriteLine("\n=== ЗАВДАННЯ ДРУГОГО РІВНЯ (Скінченний автомат на Switch) ===");
            Console.Write("Введіть текстовий образ для перевірки (шаблон _\\d+#(#|&)[A-Z]*%): ");
            string inputLvl2 = Console.ReadLine();

            bool isValidLvl2 = SyntacticAnalyzer.ValidateWithSwitch(inputLvl2);
            Console.WriteLine($"Результат аналізу: {(isValidLvl2 ? "ПРАВИЛЬНИЙ" : "НЕПРАВИЛЬНИЙ")}");

            Console.WriteLine("\n=== ЗАВДАННЯ ТРЕТЬОГО РІВНЯ (Автомат на таблиці переходів) ===");
            string fileLvl3 = "text_lvl3.txt";
            Console.WriteLine($"Читання тексту з файлу '{fileLvl3}' та розділення за допомогою Regex...");

            if (File.Exists(fileLvl3))
            {
                string fullText;
                using (StreamReader reader = new StreamReader(fileLvl3))
                {
                    fullText = reader.ReadToEnd();
                }

                string[] wordsLvl3 = Regex.Split(fullText, @"[@~]+");

                TableDrivenAnalyzer tableAnalyzer = new TableDrivenAnalyzer();

                Console.WriteLine("\nРезультати перевірки виділених слів:");
                Console.WriteLine(new string('-', 45));
                Console.WriteLine($"| {"Слово",-25} | {"Статус",-13} |");
                Console.WriteLine(new string('-', 45));

                foreach (string w in wordsLvl3)
                {
                    string cleanWord = w.Trim();
                    if (string.IsNullOrEmpty(cleanWord)) continue;

                    bool isValid = tableAnalyzer.ValidateWithTable(cleanWord);
                    Console.WriteLine($"| {cleanWord,-25} | {(isValid ? "VALID" : "INVALID"),-13} |");
                }
                Console.WriteLine(new string('-', 45));
            }

            Console.ReadLine();
        }

        static void SetupDemoFiles()
        {
            File.WriteAllLines("words_lvl1.txt", new string[] {
                "%123##ABC%",    
                "%5#%GH%",       
                "%0##%",         
                "123##ABC%",     
                "%456#&ABC%",   
                "%789##abc%",    
                "%##%"           
            });

            File.WriteAllText("text_lvl3.txt", " _123##ABC%@_55#&%~_9#&XYZ%~invalidWord@_0#%TEST%");
        }
    }


    public static class SyntacticAnalyzer
    {
        public static bool ValidateWithSwitch(string input)
        {
            if (string.IsNullOrEmpty(input)) return false;

            State currentState = State.Start;

            foreach (char c in input)
            {
                switch (currentState)
                {
                    case State.Start:
                        currentState = (c == '_') ? State.Underscore : State.Invalid;
                        break;

                    case State.Underscore:
                        currentState = char.IsDigit(c) ? State.Digits : State.Invalid;
                        break;

                    case State.Digits:
                        if (char.IsDigit(c)) currentState = State.Digits;
                        else if (c == '#') currentState = State.FirstHash;
                        else currentState = State.Invalid;
                        break;

                    case State.FirstHash:
                        currentState = (c == '#' || c == '&') ? State.SecondChar : State.Invalid;
                        break;

                    case State.SecondChar:
                        if (c >= 'A' && c <= 'Z') currentState = State.Letters;
                        else if (c == '%') currentState = State.End;
                        else currentState = State.Invalid;
                        break;

                    case State.Letters:
                        if (c >= 'A' && c <= 'Z') currentState = State.Letters;
                        else if (c == '%') currentState = State.End;
                        else currentState = State.Invalid;
                        break;

                    case State.End:
                        currentState = State.Invalid;
                        break;

                    case State.Invalid:
                        return false;
                }

                if (currentState == State.Invalid) return false;
            }

            return currentState == State.End;
        }
    }

    public class TableDrivenAnalyzer
    {
        private readonly Dictionary<(State, TokenCategory), State> transitionTable;

        public TableDrivenAnalyzer()
        {
            transitionTable = new Dictionary<(State, TokenCategory), State>();
            InitializeTable();
        }

        private void InitializeTable()
        {
            transitionTable.Add((State.Start, TokenCategory.Underscore), State.Underscore);

            transitionTable.Add((State.Underscore, TokenCategory.Digit), State.Digits);

            transitionTable.Add((State.Digits, TokenCategory.Digit), State.Digits);
            transitionTable.Add((State.Digits, TokenCategory.Hash), State.FirstHash);

            transitionTable.Add((State.FirstHash, TokenCategory.Hash), State.SecondChar);
            transitionTable.Add((State.FirstHash, TokenCategory.Ampersand), State.SecondChar);

            transitionTable.Add((State.SecondChar, TokenCategory.Letter), State.Letters);
            transitionTable.Add((State.SecondChar, TokenCategory.Percent), State.End);

            transitionTable.Add((State.Letters, TokenCategory.Letter), State.Letters);
            transitionTable.Add((State.Letters, TokenCategory.Percent), State.End);
        }

        private TokenCategory GetCategory(char c)
        {
            if (c == '_') return TokenCategory.Underscore;
            if (char.IsDigit(c)) return TokenCategory.Digit;
            if (c == '#') return TokenCategory.Hash;
            if (c == '&') return TokenCategory.Ampersand;
            if (c >= 'A' && c <= 'Z') return TokenCategory.Letter;
            if (c == '%') return TokenCategory.Percent;
            return TokenCategory.Unknown;
        }

        public bool ValidateWithTable(string word)
        {
            State currentState = State.Start;

            for (int i = 0; i < word.Length; i++)
            {
                TokenCategory category = GetCategory(word[i]);
                var key = (currentState, category);

                if (transitionTable.TryGetValue(key, out State nextState))
                {
                    currentState = nextState;
                }
                else
                {
                    currentState = State.Invalid;
                    break; 
                }
            }

            return currentState == State.End;
        }
    }
}