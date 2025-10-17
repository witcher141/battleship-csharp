using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

enum Cell { Empty, Ship, Hit, Miss }

class ShipSpec
{
    public int Size;
    public int Count;
    public ShipSpec(int size, int count) { Size = size; Count = count; }
}

class Board
{
    public const int N = 10;
    private Cell[,] grid = new Cell[N, N];

    public bool IsInBounds(int r, int c) => r >= 0 && r < N && c >= 0 && c < N;

    private bool HasAdjacentShips(int r, int c)
    {
        for (int dr = -1; dr <= 1; dr++)
        {
            for (int dc = -1; dc <= 1; dc++)
            {
                int rr = r + dr;
                int cc = c + dc;
                if (!IsInBounds(rr, cc)) continue;
                if (grid[rr, cc] == Cell.Ship) return true;
            }
        }
        return false;
    }

    public bool CanPlace(int r, int c, int size, bool hor, out string error)
    {
        error = "";
        for (int i = 0; i < size; i++)
        {
            int rr = r + (hor ? 0 : i);
            int cc = c + (hor ? i : 0);

            if (!IsInBounds(rr, cc))
            {
                error = "Ошибка: корабль выходит за границы поля.";
                return false;
            }

            if (grid[rr, cc] != Cell.Empty)
            {
                error = "Ошибка: здесь уже есть другой корабль.";
                return false;
            }

            if (HasAdjacentShips(rr, cc))
            {
                error = "Ошибка: рядом находится другой корабль (по правилам нельзя ставить вплотную).";
                return false;
            }
        }

        return true;
    }

    public void Place(int r, int c, int size, bool hor)
    {
        for (int i = 0; i < size; i++)
        {
            int rr = r + (hor ? 0 : i);
            int cc = c + (hor ? i : 0);
            grid[rr, cc] = Cell.Ship;
        }
    }
    public bool? Shoot(int r, int c, out string result)
    {
        result = "";

        if (!IsInBounds(r, c))
        {
            result = "Выстрел вне поля!";
            return null;
        }

        if (grid[r, c] == Cell.Hit || grid[r, c] == Cell.Miss)
        {
            result = "Вы уже стреляли в эту клетку.";
            return null;
        }

        if (grid[r, c] == Cell.Ship)
        {
            grid[r, c] = Cell.Hit;
            result = IsShipSunk(r, c) ? "Корабль потоплен!" : "Попадание!";
            return true;
        }

        grid[r, c] = Cell.Miss;
        result = "Мимо.";
        return false;
    }
    private bool IsShipSunk(int r, int c)
    {

        for (int dr = -1; dr <= 1; dr++)
        {
            for (int dc = -1; dc <= 1; dc++)
            {
                if (Math.Abs(dr) == Math.Abs(dc)) continue;
                int rr = r, cc = c;
                while (IsInBounds(rr, cc))
                {
                    if (grid[rr, cc] == Cell.Ship) return false;
                    if (grid[rr, cc] != Cell.Hit) break;
                    rr += dr; cc += dc;
                }
            }
        }
        return true;
    }
    public string GetFoggedRow(int row)
    {
        string line = $"{row + 1,2} ";
        for (int c = 0; c < N; c++)
        {
            char ch = grid[row, c] switch
            {
                Cell.Hit => 'X',
                Cell.Miss => 'o',
                _ => '.'
            };
            line += $" {ch}";
        }
        return line;
    }
    public void PrintOwn()
    {
        Console.Write("   ");
        for (int col = 0; col < N; col++) Console.Write($" {(char)('A' + col)}");
        Console.WriteLine();
        for (int r = 0; r < N; r++)
        {
            Console.Write($"{r + 1,2} ");
            for (int c = 0; c < N; c++)
            {
                char ch = grid[r, c] switch
                {
                    Cell.Empty => '.',
                    Cell.Ship => 'S',
                    Cell.Hit => 'X',
                    Cell.Miss => 'o',
                    _ => '?'
                };
                Console.Write($" {ch}");
            }
            Console.WriteLine();
        }
    }
    public bool HasShipsLeft()
    {
        for (int r = 0; r < N; r++)
            for (int c = 0; c < N; c++)
                if (grid[r, c] == Cell.Ship)
                    return true;
        return false;
    }
}
class Program
{
    static bool TryParseCoord(string part1, string part2, out int r, out int c)
    {
        r = -1; c = -1;
        string token = (part1 ?? "").Trim().ToUpper();
        var m = Regex.Match(token, @"^([A-J])\s*(10|[1-9])$");
        if (m.Success)
        {
            c = m.Groups[1].Value[0] - 'A';
            r = int.Parse(m.Groups[2].Value) - 1;
            return true;
        }

        if (!string.IsNullOrWhiteSpace(part2))
        {
            string a = part1.Trim().ToUpper();
            string b = part2.Trim();
            if (a.Length == 1 && a[0] >= 'A' && a[0] <= 'J' && int.TryParse(b, out int rowNum))
            {
                if (rowNum >= 1 && rowNum <= 10)
                {
                    c = a[0] - 'A';
                    r = rowNum - 1;
                    return true;
                }
            }
        }

        return false;
    }

    static bool TryParsePlacementInput(string input, int shipSize, out int r, out int c, out bool hor, out string error)
    {
        r = -1; c = -1; hor = true; error = null;
        if (string.IsNullOrWhiteSpace(input))
        {
            error = "Пустой ввод.";
            return false;
        }

        var parts = Regex.Split(input.Trim(), @"\s+");
        if (parts.Length == 1)
        {
            var m = Regex.Match(parts[0].ToUpper(), @"^([A-J])(10|[1-9])([HV])?$");
            if (m.Success)
            {
                string coord = m.Groups[1].Value + m.Groups[2].Value;
                string orient = m.Groups[3].Success ? m.Groups[3].Value : null;
                if (!TryParseCoord(coord, null, out r, out c))
                {
                    error = "Невозможно распознать координату.";
                    return false;
                }
                if (!string.IsNullOrEmpty(orient))
                    hor = orient == "H";
                else
                    hor = true;
                return true;
            }
        }

        if (parts.Length >= 1)
        {
            if (parts.Length == 2)
            {
                string p0 = parts[0], p1 = parts[1];
                if (Regex.IsMatch(p1, @"^[HVhv]$"))
                {
                    if (!TryParseCoord(p0, null, out r, out c))
                    {
                        error = "Неверная координата.";
                        return false;
                    }
                    hor = p1.ToUpper() == "H";
                    return true;
                }
                if (TryParseCoord(p0, p1, out r, out c))
                {
                    hor = true;
                    return true;
                }
                if (TryParseCoord(p0, null, out r, out c))
                {
                    error = "Не удалось распознать ориентацию (ожидается H или V) или второй параметр некорректен.";
                    return false;
                }
            }
            else if (parts.Length == 3)
            {
                if (TryParseCoord(parts[0], parts[1], out r, out c))
                {
                    if (Regex.IsMatch(parts[2], @"^[HVhv]$"))
                    {
                        hor = parts[2].ToUpper() == "H";
                        return true;
                    }
                    else
                    {
                        error = "Ориентация должна быть H или V.";
                        return false;
                    }
                }
            }
        }

        error = "Не удалось распарсить ввод. Пример верного ввода: \"A7 H\" или \"C10 V\" или \"J1\" (для 1-палубного).";
        return false;
    }

    static Board PlaceShipsForPlayer(int playerNumber)
    {
        var board = new Board();
        var specs = new List<ShipSpec> {
        new ShipSpec(4,1),
        new ShipSpec(3,2),
        new ShipSpec(2,3),
        new ShipSpec(1,4)
    };


        Console.Clear();
        Console.WriteLine($"\n=== Расстановка игрока {playerNumber} ===");
        Console.WriteLine("Координаты: буква A-J и число 1-10. Примеры: A7 H, C10 V, J1");
        Console.WriteLine("Ориентация H = горизонтально, V = вертикально.");
        Console.WriteLine("Введите 'exit' чтобы прервать (не рекомендуется).");
        Console.WriteLine();

        int fieldTop = Console.CursorTop;

        int msgTop = fieldTop + Board.N + 1;

        int msgLines = 4;

        foreach (var spec in specs)
        {
            for (int idx = 0; idx < spec.Count; idx++)
            {
                while (true)
                {
                    Console.SetCursorPosition(0, fieldTop);
                    board.PrintOwn();

                    for (int i = 0; i < msgLines; i++)
                    {
                        try
                        {
                            Console.SetCursorPosition(0, msgTop + i);
                            Console.Write(new string(' ', Math.Max(80, Console.WindowWidth)));
                        }
                        catch { }
                    }
                    try
                    {
                        Console.SetCursorPosition(0, msgTop);
                    }
                    catch { }
                    Console.WriteLine($"Игрок {playerNumber} — расстановка (корабль {spec.Size}-палубный, {idx + 1}/{spec.Count})");
                    Console.Write("Введите позицию и ориентацию (пример \"A7 H\"): ");

                    string? line = ReadInputOrExit() ?? "";

                    if (line.Trim().ToLower() == "exit")
                    {
                        Console.SetCursorPosition(0, msgTop + 1);
                        Console.WriteLine("Ввод прерван пользователем.");
                        Environment.Exit(0);
                    }

                    if (!TryParsePlacementInput(line, spec.Size, out int r, out int c, out bool hor, out string? error))
                    {
                        try { Console.SetCursorPosition(0, msgTop + 1); } catch { }
                        Console.WriteLine();
                        Console.WriteLine($"Ошибка: {error}");
                        Console.WriteLine("Нажмите Enter и попробуйте снова...");

                        ReadInputOrExit();

                        int clearLines = msgLines + 2;
                        for (int i = 0; i < clearLines; i++)
                        {
                            try
                            {
                                Console.SetCursorPosition(0, msgTop + i);
                                Console.Write(new string(' ', Console.WindowWidth));
                            }
                            catch { }
                        }

                        try { Console.SetCursorPosition(0, msgTop); } catch { }
                        continue;
                    }

                    if (!board.CanPlace(r, c, spec.Size, hor, out string placeError))
                    {
                        try { Console.SetCursorPosition(0, msgTop + 1); } catch { }
                        Console.WriteLine();
                        Console.WriteLine($"Ошибка: {placeError}");
                        Console.WriteLine("Нажмите Enter и попробуйте другое место...");

                        ReadInputOrExit();

                        int clearLines = msgLines + 2;
                        for (int i = 0; i < clearLines; i++)
                        {
                            try
                            {
                                Console.SetCursorPosition(0, msgTop + i);
                                Console.Write(new string(' ', Console.WindowWidth));
                            }
                            catch { }
                        }

                        try { Console.SetCursorPosition(0, msgTop); } catch { }
                        continue;
                    }

                    board.Place(r, c, spec.Size, hor);
                    break;
                }
            }
        }
        Console.Clear();
        Console.WriteLine($"=== Итоговая расстановка игрока {playerNumber} ===");
        Console.WriteLine();
        board.PrintOwn();
        Console.WriteLine();
        Console.WriteLine("Нажмите Enter, чтобы продолжить...");
        ReadInputOrExit();
        return board;
    }
    static void PrintBothBoardsSideBySide(Board own, Board enemy)
    {
        Console.Clear();
        Console.WriteLine("      (Ваше поле)                  (Поле соперника)");
        Console.WriteLine();

        Console.Write("   ");
        for (int col = 0; col < Board.N; col++) Console.Write($" {(char)('A' + col)}");
        Console.Write("        ");
        for (int col = 0; col < Board.N; col++) Console.Write($" {(char)('A' + col)}");
        Console.WriteLine();

        for (int r = 0; r < Board.N; r++)
        {
            string ownRow = $"{r + 1,2} ";
            for (int c = 0; c < Board.N; c++)
            {
                char ch = own.GetType().GetField("grid", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                    ?.GetValue(own) is Cell[,] g ? g[r, c] switch
                    {
                        Cell.Empty => '.',
                        Cell.Ship => 'S',
                        Cell.Hit => 'X',
                        Cell.Miss => 'o',
                        _ => '?'
                    } : '?';
                ownRow += $" {ch}";
            }

            string enemyRow = enemy.GetFoggedRow(r);
            Console.WriteLine($"{ownRow}     {enemyRow}");
        }
    }

    static void Main()
    {
        Console.Clear();
        Console.WriteLine("=== Морской бой: этап 1 — расстановка кораблей ===");
        Board board1 = PlaceShipsForPlayer(1);
        Console.Clear();
        Board board2 = PlaceShipsForPlayer(2);
        Console.Clear();

        Console.WriteLine("=== Этап 2 — Игра начинается! ===");
        int currentPlayer = 1;
        var boards = new[] { board1, board2 };

        while (true)
        {
            var attacker = boards[currentPlayer - 1];
            var defender = boards[2 - currentPlayer];
            Console.Clear();
            Console.WriteLine($"=== Сейчас ходит игрок {currentPlayer} ===");
            Console.WriteLine("Нажмите Enter, чтобы начать свой ход...");
            ReadInputOrExit();
            Console.Clear();
            Console.WriteLine($"Ход игрока {currentPlayer}:");
            PrintBothBoardsSideBySide(attacker, defender);

            Console.Write("Введите координату для выстрела (например, B7): ");
            string input = ReadInputOrExit().Trim().ToUpper() ?? "";

            if (!TryParseCoord(input, null, out int r, out int c))
            {
                Console.WriteLine("Неверный ввод! Нажмите Enter и попробуйте снова...");
                Console.ReadLine();
                continue;
            }

            bool? hit = defender.Shoot(r, c, out string result);
                Console.WriteLine(result);
                if (hit == null)
                {
                Console.WriteLine("Ход не засчитан, попробуйте другую клетку...");
                Console.ReadLine();
                continue;
                }

                if (!defender.HasShipsLeft())
                {
                    Console.WriteLine($"\n🎉 Игрок {currentPlayer} победил! Все корабли противника потоплены!");
                    break;
                }

                Console.WriteLine("Нажмите Enter, чтобы продолжить...");
                Console.ReadLine();

                if (hit == false)
                currentPlayer = 3 - currentPlayer;
        }
    }
    static string ReadInputOrExit()
    {
        string? input = Console.ReadLine();
        if (input != null && input.Trim().ToLower() == "exit")
        {
            Console.WriteLine("Выход из игры...");
            Environment.Exit(0);
        }
        return input ?? "";
    }
}
