using System;
using System.Collections.Generic;
using System.Linq;

namespace DfaMinimization
{
    class Program
    {
        static void Main(string[] args)
        {
            var states = new List<int> { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13 };
            var alphabet = new List<string> { "0", "1" };

            var transitionFunction = new Dictionary<int, Dictionary<string, int>>
            {
                { 0, new Dictionary<string, int> { { "0", 1 }, { "1", 2 } } },
                { 1, new Dictionary<string, int> { { "0", 3 }, { "1", 4 } } },
                { 2, new Dictionary<string, int> { { "0", 3 }, { "1", 5 } } },
                { 3, new Dictionary<string, int> { { "0", 1 }, { "1", 6 } } },
                { 4, new Dictionary<string, int> { { "0", 1 }, { "1", 7 } } },
                { 5, new Dictionary<string, int> { { "0", 1 }, { "1", 8 } } },
                { 6, new Dictionary<string, int> { { "0", 3 }, { "1", 9 } } },
                { 7, new Dictionary<string, int> { { "0", 10 }, { "1", 9 } } },
                { 8, new Dictionary<string, int> { { "0", 3 }, { "1", 5 } } },
                { 9, new Dictionary<string, int> { { "0", 11 }, { "1", 7 } } },
                { 10, new Dictionary<string, int> { { "0", 11 }, { "1", 12 } } },
                { 11, new Dictionary<string, int> { { "0", 10 }, { "1", 13 } } },
                { 12, new Dictionary<string, int> { { "0", 10 }, { "1", 9 } } },
                { 13, new Dictionary<string, int> { { "0", 11 }, { "1", 7 } } }
            };

            int startState = 0;
            var acceptStates = new List<int> { 1, 2, 6, 8, 9, 10, 13 };

            // Создание и минимизация
            var dfa = new DFA<int>(states, alphabet, transitionFunction, startState, acceptStates);
            var minimizedDfa = dfa.Minimize();

            Console.Write("Минимизированные состояния: [");
            Console.Write(string.Join(", ", minimizedDfa.States.Select(s =>
                "[" + string.Join(", ", s) + "]"
            )));
            Console.WriteLine("]");

            Console.WriteLine("Минимизированная функция переходов:");
            foreach (var kvp in minimizedDfa.TransitionFunction.OrderBy(k => k.Key))
            {
                int stateIdx = kvp.Key;
                var transitions = kvp.Value;
                foreach (var trans in transitions)
                {
                    string symbol = trans.Key;
                    int nextState = trans.Value;
                    Console.WriteLine($"  {stateIdx} --{symbol}--> {nextState}");
                }
            }

            Console.WriteLine($"Начальное состояние: {minimizedDfa.StartState}");
            Console.WriteLine($"Принимающие состояния: [{string.Join(", ", minimizedDfa.AcceptStates)}]");
        }
    }

    // Класс DFA
    // TState - тип данных, представляющий состояние (int для исходного, List<int> для минимизированного)
    public class DFA<TState>
    {
        public List<TState> States { get; set; }
        public List<string> Alphabet { get; set; }
        // Ключ словаря - индекс состояния (для input это само число, для minimized это индекс группы)
        public Dictionary<int, Dictionary<string, int>> TransitionFunction { get; set; }
        public int StartState { get; set; } // Храним как индекс или ID
        public List<int> AcceptStates { get; set; } // Храним ID принимающих состояний

        public DFA(List<TState> states, List<string> alphabet, Dictionary<int, Dictionary<string, int>> transitionFunction, int startState, List<int> acceptStates)
        {
            States = states;
            Alphabet = alphabet;
            TransitionFunction = transitionFunction;
            StartState = startState;
            AcceptStates = acceptStates;
        }

        // Метод минимизации. Возвращает новый DFA, где состояния - это списки исходных int-ов.
        public DFA<List<int>> Minimize()
        {
            // Приводим текущие состояния к int, так как мы знаем, что входной DFA<int>
            // Для универсальности считаем, что TState исходного - это int
            var currentStates = States.Cast<int>().ToList();
            var acceptSet = new HashSet<int>(AcceptStates);

            var nonAcceptStates = currentStates.Where(s => !acceptSet.Contains(s)).ToList();

            // Начальное разбиение: [Принимающие, Непринимающие]
            var partitions = new List<List<int>>();
            if (acceptSet.Count > 0) partitions.Add(acceptSet.OrderBy(x => x).ToList());
            if (nonAcceptStates.Count > 0) partitions.Add(nonAcceptStates.OrderBy(x => x).ToList());

            while (true)
            {
                var newPartitions = new List<List<int>>();

                foreach (var partition in partitions)
                {
                    // Группируем состояния внутри текущей партиции
                    var groups = partition.GroupBy(state =>
                    {
                        // Формируем "сигнатуру" переходов для состояния:
                        // Для каждого символа алфавита ищем индекс партиции, в которую ведет переход
                        var signature = new List<int>();
                        foreach (var symbol in Alphabet)
                        {
                            int nextState = TransitionFunction[state][symbol];
                            // Ищем индекс партиции, содержащей nextState
                            int partitionIndex = partitions.FindIndex(p => p.Contains(nextState));
                            signature.Add(partitionIndex);
                        }
                        // Возвращаем строковое представление сигнатуры для группировки
                        return string.Join(",", signature);
                    });

                    foreach (var group in groups)
                    {
                        newPartitions.Add(group.OrderBy(x => x).ToList());
                    }
                }

                if (ArePartitionsEqual(partitions, newPartitions))
                {
                    break;
                }

                partitions = newPartitions;
            }

            // Формирование минимизированного автомата
            var minimizedStates = partitions;

            // Находим индекс партиции, где лежит старое начальное состояние
            int minimizedStartState = partitions.FindIndex(p => p.Contains(StartState));

            // Находим индексы партиций, которые являются принимающими (содержат старые принимающие)
            var minimizedAcceptStates = new List<int>();
            for (int i = 0; i < partitions.Count; i++)
            {
                // Пересечение множеств
                if (partitions[i].Any(s => acceptSet.Contains(s)))
                {
                    minimizedAcceptStates.Add(i);
                }
            }

            // Строим новую таблицу переходов
            var minimizedTransitionFunction = new Dictionary<int, Dictionary<string, int>>();
            for (int i = 0; i < partitions.Count; i++)
            {
                minimizedTransitionFunction[i] = new Dictionary<string, int>();

                int representative = partitions[i][0];

                foreach (var symbol in Alphabet)
                {
                    int nextStateOld = TransitionFunction[representative][symbol];
                    int nextStateNewIndex = partitions.FindIndex(p => p.Contains(nextStateOld));
                    minimizedTransitionFunction[i][symbol] = nextStateNewIndex;
                }
            }

            return new DFA<List<int>>(minimizedStates, Alphabet, minimizedTransitionFunction, minimizedStartState, minimizedAcceptStates);
        }

        // Вспомогательный метод для проверки равенства разбиений
        private bool ArePartitionsEqual(List<List<int>> p1, List<List<int>> p2)
        {
            if (p1.Count != p2.Count) return false;

            for (int i = 0; i < p1.Count; i++)
            {
                // Ищем такое же множество в p2
                bool found = false;
                foreach (var sub2 in p2)
                {
                    if (p1[i].SequenceEqual(sub2))
                    {
                        found = true;
                        break;
                    }
                }
                if (!found) return false;
            }
            return true;
        }
    }
}