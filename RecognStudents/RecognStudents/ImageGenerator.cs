using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NeuralNetwork1
{
    /// <summary>
    /// Тип фигуры
    /// </summary>
    public enum FigureType : byte { Hyundai = 0, Mercedes, Opel, Volkswagen, Mazda, Toyota, Lexus, Undef };

    public class GenerateImage
    {
        /// <summary>
        /// Бинарное представление образа
        /// </summary>
        public bool[,] img = new bool[200, 200];

        private Random rand = new Random();

        /// <summary>
        /// Текущая сгенерированная фигура
        /// </summary>
        public FigureType currentFigure = FigureType.Undef;

        /// <summary>
        /// Количество классов генерируемых фигур (7 - максимум)
        /// </summary>
        public int FigureCount { get; set; } = 7;

        /// <summary>
        /// Диапазон смещения центра фигуры
        /// </summary>
        public int FigureCenterGitter { get; set; } = 50;

        /// <summary>
        /// Диапазон разброса размера фигур
        /// </summary>
        public int FigureSizeGitter { get; set; } = 50;

        /// <summary>
        /// Базовый размер фигур
        /// </summary>
        public int FigureSize { get; set; } = 100;

        // === НОВОЕ: Толщина линий (изменяемая) ===
        private int _lineThickness = 3;
        public int LineThickness
        {
            get => _lineThickness;
            set => _lineThickness = Math.Max(1, Math.Min(value, 10));
        }

        /// <summary>
        /// Очистка образа
        /// </summary>
        public void ClearImage()
        {
            for (int i = 0; i < 200; ++i)
                for (int j = 0; j < 200; ++j)
                    img[i, j] = false;
        }

        public Sample GenerateFigure()
        {
            generate_figure();
            double[] input = new double[400];
            for (int i = 0; i < 400; i++)
                input[i] = 0;

            FigureType type = currentFigure;

            for (int i = 0; i < 200; i++)
                for (int j = 0; j < 200; j++)
                    if (img[i, j])
                    {
                        input[i] += 1;
                        input[200 + j] += 1;
                    }
            return new Sample(input, FigureCount, type);
        }

        // === НОВОЕ: Генерация с аугментацией ===
        public Sample GenerateFigureWithAugmentation()
        {
            // Случайная толщина линий (имитация разного нажима)
            _lineThickness = rand.Next(3, 8);

            generate_figure();

            // Случайные искажения
            if (rand.NextDouble() > 0.5)
                AddNoise(rand.Next(1, 5));  // Добавляем шум

            if (rand.NextDouble() > 0.7)
                Dilate();  // Утолщаем линии

            double[] input = new double[400];
            FigureType type = currentFigure;

            for (int i = 0; i < 200; i++)
                for (int j = 0; j < 200; j++)
                    if (img[i, j])
                    {
                        input[i] += 1;
                        input[200 + j] += 1;
                    }
            return new Sample(input, FigureCount, type);
        }

        // === НОВОЕ: Добавление шума ===
        private void AddNoise(int percent)
        {
            int noisePixels = (200 * 200 * percent) / 100;
            for (int i = 0; i < noisePixels; i++)
            {
                int x = rand.Next(5, 195);
                int y = rand.Next(5, 195);
                img[x, y] = true;
            }
        }

        // === НОВОЕ: Морфологическое расширение (утолщение линий) ===
        private void Dilate()
        {
            bool[,] newImg = new bool[200, 200];

            for (int i = 2; i < 198; i++)
            {
                for (int j = 2; j < 198; j++)
                {
                    if (img[i, j])
                    {
                        // Расширяем на соседние пиксели
                        for (int di = -1; di <= 1; di++)
                            for (int dj = -1; dj <= 1; dj++)
                                newImg[i + di, j + dj] = true;
                    }
                }
            }

            img = newImg;
        }

        private Point GetLeftUpperPoint()
        {
            int x = 100 - FigureSize / 2 + rand.Next(-FigureSizeGitter / 2, FigureSizeGitter / 2);
            int y = 100 - FigureSize / 2 + rand.Next(-FigureSizeGitter / 2, FigureSizeGitter / 2);
            return new Point(x, y);
        }

        private Point GetRightDownPoint()
        {
            int x = 100 + FigureSize / 2 + rand.Next(-FigureSizeGitter / 2, FigureSizeGitter / 2);
            int y = 100 + FigureSize / 2 + rand.Next(-FigureSizeGitter / 2, FigureSizeGitter / 2);
            return new Point(x, y);
        }

        private Point GetCenterPoint()
        {
            int x = 100 + rand.Next(-FigureSizeGitter / 2, FigureSizeGitter / 2);
            int y = 100 + rand.Next(-FigureSizeGitter / 2, FigureSizeGitter / 2);
            return new Point(x, y);
        }

        // === ИЗМЕНЕНО: Рисование линии с переменной толщиной ===
        private void Bresenham(int x, int y, int x2, int y2)
        {
            int w = x2 - x;
            int h = y2 - y;
            int dx1 = 0, dy1 = 0, dx2 = 0, dy2 = 0;
            if (w < 0) dx1 = -1; else if (w > 0) dx1 = 1;
            if (h < 0) dy1 = -1; else if (h > 0) dy1 = 1;
            if (w < 0) dx2 = -1; else if (w > 0) dx2 = 1;
            int longest = Math.Abs(w);
            int shortest = Math.Abs(h);

            if (!(longest > shortest))
            {
                longest = Math.Abs(h);
                shortest = Math.Abs(w);
                if (h < 0) dy2 = -1; else if (h > 0) dy2 = 1;
                dx2 = 0;
            }

            int numerator = longest >> 1;
            for (int i = 0; i <= longest; i++)
            {
                // === ИЗМЕНЕНО: Рисуем с заданной толщиной ===
                DrawThickPoint(x, y, _lineThickness);

                numerator += shortest;
                if (!(numerator < longest))
                {
                    numerator -= longest;
                    x += dx1;
                    y += dy1;
                }
                else
                {
                    x += dx2;
                    y += dy2;
                }
            }
        }

        // === НОВОЕ: Рисование точки с заданной толщиной ===
        private void DrawThickPoint(int x, int y, int thickness)
        {
            int half = thickness / 2;
            for (int dx = -half; dx <= half; dx++)
            {
                for (int dy = -half; dy <= half; dy++)
                {
                    int nx = x + dx;
                    int ny = y + dy;
                    if (nx >= 0 && nx < 200 && ny >= 0 && ny < 200)
                    {
                        img[nx, ny] = true;
                    }
                }
            }
        }

        // === ИЗМЕНЕНО: Рисование эллипса с переменной толщиной ===
        private void DrawEllipse(int centerX, int centerY, int radiusX, int radiusY)
        {
            for (double angle = 0; angle < 2 * Math.PI; angle += 0.01)
            {
                int x = (int)(centerX + radiusX * Math.Cos(angle));
                int y = (int)(centerY + radiusY * Math.Sin(angle));
                DrawThickPoint(x, y, _lineThickness);
            }
        }

        private void DrawLineOnEllipse(int centerX, int centerY, int radiusX, int radiusY, double startAngle, double endAngle)
        {
            int startX = (int)(centerX + radiusX * Math.Cos(startAngle));
            int startY = (int)(centerY + radiusY * Math.Sin(startAngle));
            int endX = (int)(centerX + radiusX * Math.Cos(endAngle));
            int endY = (int)(centerY + radiusY * Math.Sin(endAngle));
            Bresenham(startX, startY, endX, endY);
        }

        public bool create_hyundai()
        {
            currentFigure = FigureType.Hyundai;

            Point leftUpper = GetLeftUpperPoint();
            Point downLeft = GetRightDownPoint();

            int width = downLeft.X - leftUpper.X;
            int height = downLeft.Y - leftUpper.Y;
            int centerX = leftUpper.X + width / 2;
            int centerY = leftUpper.Y + height / 2;

            int outerEllipseWidth = width / 2;
            int outerEllipseHeight = height / 4;
            DrawEllipse(centerX, centerY, outerEllipseWidth, outerEllipseHeight);

            DrawLineOnEllipse(centerX, centerY, outerEllipseWidth, outerEllipseHeight, -Math.PI / 4, Math.PI / 2.5);
            DrawLineOnEllipse(centerX, centerY, outerEllipseWidth, outerEllipseHeight, Math.PI - Math.PI / 4, Math.PI + Math.PI / 2.5);
            DrawLineOnEllipse(centerX, centerY, outerEllipseWidth, outerEllipseHeight, -Math.PI / 4, Math.PI - Math.PI / 4);

            return true;
        }

        public bool create_opel()
        {
            currentFigure = FigureType.Opel;

            Point leftUpper = GetLeftUpperPoint();
            Point downLeft = GetRightDownPoint();

            int width = downLeft.X - leftUpper.X;
            int height = downLeft.Y - leftUpper.Y;
            int centerX = leftUpper.X + width / 2;
            int centerY = leftUpper.Y + height / 2;

            int outerEllipseWidth = width / 2;
            int outerEllipseHeight = height / 2;
            DrawEllipse(centerX, centerY, outerEllipseWidth, outerEllipseHeight);

            int endX_1 = (int)(centerX + outerEllipseWidth * Math.Cos(11 * Math.PI / 6) - outerEllipseWidth / 1.5);
            int endY_1 = (int)(centerY + outerEllipseHeight * Math.Sin(11 * Math.PI / 6) + outerEllipseHeight / 3);

            int endX_2 = (int)(centerX + outerEllipseWidth * Math.Cos(5 * Math.PI / 6) + outerEllipseWidth / 1.5);
            int endY_2 = (int)(centerY + outerEllipseHeight * Math.Sin(5 * Math.PI / 6) - outerEllipseHeight / 3);

            Bresenham(endX_1, endY_1, endX_2, endY_2);
            Bresenham(endX_1, endY_1, centerX - (int)(outerEllipseWidth * 1.2), endY_1);
            Bresenham(endX_2, endY_2, centerX + (int)(outerEllipseWidth * 1.2), endY_2);

            return true;
        }

        private void DrawCircle(int centerX, int centerY, int radius)
        {
            for (double angle = 0; angle < 2 * Math.PI; angle += 0.01)
            {
                int x = (int)(centerX + radius * Math.Cos(angle));
                int y = (int)(centerY + radius * Math.Sin(angle));
                DrawThickPoint(x, y, _lineThickness);
            }
        }

        public bool create_mercedes()
        {
            currentFigure = FigureType.Mercedes;

            Point leftUpper = GetLeftUpperPoint();
            Point downLeft = GetRightDownPoint();

            int width = downLeft.X - leftUpper.X;
            int height = downLeft.Y - leftUpper.Y;
            int centerX = leftUpper.X + width / 2;
            int centerY = leftUpper.Y + height / 2;

            int outerEllipseWidth = width / 2;
            int outerEllipseHeight = height / 2;
            DrawEllipse(centerX, centerY, outerEllipseWidth, outerEllipseHeight);

            int endX_1 = (int)(centerX + outerEllipseWidth * Math.Cos(Math.PI / 6));
            int endY_1 = (int)(centerY + outerEllipseHeight * Math.Sin(Math.PI / 6));

            int endX_2 = (int)(centerX + outerEllipseWidth * Math.Cos(-Math.PI / 2));
            int endY_2 = (int)(centerY + outerEllipseHeight * Math.Sin(-Math.PI / 2));

            int endX_3 = (int)(centerX + outerEllipseWidth * Math.Cos(5 * Math.PI / 6));
            int endY_3 = (int)(centerY + outerEllipseHeight * Math.Sin(5 * Math.PI / 6));

            Bresenham(centerX, centerY, endX_1, endY_1);
            Bresenham(centerX, centerY, endX_2, endY_2);
            Bresenham(centerX, centerY, endX_3, endY_3);

            return true;
        }

        public bool create_volkswagen()
        {
            currentFigure = FigureType.Volkswagen;

            Point leftUpper = GetLeftUpperPoint();
            Point downLeft = GetRightDownPoint();

            int width = downLeft.X - leftUpper.X;
            int height = downLeft.Y - leftUpper.Y;
            int centerX = leftUpper.X + width / 2;
            int centerY = leftUpper.Y + height / 2;

            int outerEllipseWidth = width / 2;
            int outerEllipseHeight = height / 2;
            DrawEllipse(centerX, centerY, outerEllipseWidth, outerEllipseHeight);

            // V - две линии сверху к центру
            int endX_1 = (int)(centerX + outerEllipseWidth * Math.Cos(-7 * Math.PI / 12));
            int endY_1 = (int)(centerY + outerEllipseHeight * Math.Sin(-7 * Math.PI / 12));

            int endX_2 = (int)(centerX + outerEllipseWidth * Math.Cos(-5 * Math.PI / 12));
            int endY_2 = (int)(centerY + outerEllipseHeight * Math.Sin(-5 * Math.PI / 12));

            Bresenham(centerX, centerY, endX_1, endY_1);
            Bresenham(centerX, centerY, endX_2, endY_2);

            // W - две линии от центра вниз + две боковые
            int endX_3 = (int)(centerX + outerEllipseWidth * Math.Cos(5 * Math.PI / 12));
            int endY_3 = (int)(centerY + outerEllipseHeight * Math.Sin(5 * Math.PI / 12));

            int endX_4 = (int)(centerX + outerEllipseWidth * Math.Cos(7 * Math.PI / 12));
            int endY_4 = (int)(centerY + outerEllipseHeight * Math.Sin(7 * Math.PI / 12));

            Bresenham(centerX, centerY, endX_3, endY_3);
            Bresenham(centerX, centerY, endX_4, endY_4);

            int endX_5 = (int)(centerX + outerEllipseWidth * Math.Cos(-Math.PI / 4));
            int endY_5 = (int)(centerY + outerEllipseHeight * Math.Sin(-Math.PI / 4));

            int endX_6 = (int)(centerX + outerEllipseWidth * Math.Cos(-3 * Math.PI / 4));
            int endY_6 = (int)(centerY + outerEllipseHeight * Math.Sin(-3 * Math.PI / 4));

            Bresenham(endX_3, endY_3, endX_5, endY_5);
            Bresenham(endX_4, endY_4, endX_6, endY_6);

            return true;
        }

        public bool create_mazda()
        {
            currentFigure = FigureType.Mazda;

            Point leftUpper = GetLeftUpperPoint();
            Point downLeft = GetRightDownPoint();

            int width = downLeft.X - leftUpper.X;
            int height = downLeft.Y - leftUpper.Y;
            int centerX = leftUpper.X + width / 2;
            int centerY = leftUpper.Y + height / 2;

            int outerEllipseWidth = width / 2;
            int outerEllipseHeight = height / 2;
            DrawEllipse(centerX, centerY, outerEllipseWidth, outerEllipseHeight);

            // Крылья буквы M
            int endX_1 = (int)(centerX + outerEllipseWidth * Math.Cos(-Math.PI / 6));
            int endY_1 = (int)(centerY + outerEllipseHeight * Math.Sin(-Math.PI / 6));

            int endX_2 = (int)(centerX + outerEllipseWidth * Math.Cos(-5 * Math.PI / 6));
            int endY_2 = (int)(centerY + outerEllipseHeight * Math.Sin(-5 * Math.PI / 6));

            Bresenham(centerX + outerEllipseWidth / 6, centerY, endX_1, endY_1);
            Bresenham(centerX - outerEllipseWidth / 6, centerY, endX_2, endY_2);

            Bresenham(centerX + outerEllipseWidth / 6, centerY, centerX, centerY + outerEllipseHeight / 3);
            Bresenham(centerX - outerEllipseWidth / 6, centerY, centerX, centerY + outerEllipseHeight / 3);

            return true;
        }

        public bool create_toyota()
        {
            currentFigure = FigureType.Toyota;

            Point leftUpper = GetLeftUpperPoint();
            Point downLeft = GetRightDownPoint();

            int width = downLeft.X - leftUpper.X;
            int height = downLeft.Y - leftUpper.Y;
            int centerX = leftUpper.X + width / 2;
            int centerY = leftUpper.Y + height / 2;

            int outerEllipseWidth = width / 2;
            int outerEllipseHeight = height / 4;

            // Три эллипса Toyota
            DrawEllipse(centerX, centerY, outerEllipseWidth, outerEllipseHeight);
            DrawEllipse(centerX, centerY - outerEllipseHeight / 2, (int)(outerEllipseWidth / 1.25), (int)(outerEllipseHeight / 2.4));
            DrawEllipse(centerX, centerY, outerEllipseWidth / 4, outerEllipseHeight);

            return true;
        }

        public bool create_lexus()
        {
            currentFigure = FigureType.Lexus;

            Point leftUpper = GetLeftUpperPoint();
            Point downLeft = GetRightDownPoint();

            int width = downLeft.X - leftUpper.X;
            int height = downLeft.Y - leftUpper.Y;
            int centerX = leftUpper.X + width / 2;
            int centerY = leftUpper.Y + height / 2;

            int outerEllipseWidth = width / 2;
            int outerEllipseHeight = height / 4;
            DrawEllipse(centerX, centerY, outerEllipseWidth, outerEllipseHeight);

            int endX_1 = (int)(centerX + outerEllipseWidth * Math.Cos(Math.PI / 6));
            int endY_1 = (int)(centerY + outerEllipseHeight * Math.Sin(Math.PI / 6));

            Bresenham(centerX - outerEllipseWidth / 2, endY_1, endX_1, endY_1);

            int endX_2 = (int)(centerX + outerEllipseWidth * Math.Cos(-5 * Math.PI / 12));
            int endY_2 = (int)(centerY + outerEllipseHeight * Math.Sin(-5 * Math.PI / 12));

            Bresenham(centerX - outerEllipseWidth / 2, endY_1, endX_2, endY_2);

            return true;
        }

        public void generate_figure(FigureType type = FigureType.Undef)
        {
            if (type == FigureType.Undef || (int)type >= FigureCount)
                type = (FigureType)rand.Next(FigureCount);
            ClearImage();

            // === НОВОЕ: Случайная толщина для каждой фигуры ===
            _lineThickness = rand.Next(3, 7);

            switch (type)
            {
                case FigureType.Hyundai: create_hyundai(); break;
                case FigureType.Mercedes: create_mercedes(); break;
                case FigureType.Opel: create_opel(); break;
                case FigureType.Volkswagen: create_volkswagen(); break;
                case FigureType.Mazda: create_mazda(); break;
                case FigureType.Toyota: create_toyota(); break;
                case FigureType.Lexus: create_lexus(); break;

                default:
                    type = FigureType.Undef;
                    throw new Exception("WTF?!!! Не могу я создать такую фигуру!");
            }
        }

        /// <summary>
        /// Возвращает битовое изображение для вывода образа
        /// </summary>
        public Bitmap GenBitmap()
        {
            Bitmap drawArea = new Bitmap(200, 200);
            for (int i = 0; i < 200; ++i)
                for (int j = 0; j < 200; ++j)
                    if (img[i, j])
                        drawArea.SetPixel(i, j, Color.Black);
            return drawArea;
        }
    }
}