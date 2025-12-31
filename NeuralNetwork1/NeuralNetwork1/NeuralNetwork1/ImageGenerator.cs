using Newtonsoft.Json;
using System;
using System.IO;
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
        
        //  private int margin = 50;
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
        /// Диапазон смещения центра фигуры (по умолчанию +/- 20 пикселов от центра)
        /// </summary>
        public int FigureCenterGitter { get; set; } = 50;

        /// <summary>
        /// Диапазон разброса размера фигур
        /// </summary>
        public int FigureSizeGitter { get; set; } = 50;

        /// <summary>
        /// Диапазон разброса размера фигур
        /// </summary>
        public int FigureSize { get; set; } = 100;
        
        /// <summary>
        /// Очистка образа
        /// </summary>
        public void ClearImage()
        {
            for (int i = 0; i < 200; ++i)
                for (int j = 0; j < 200; ++j)
                    img[i, j] = false;


        }

        public static bool[,] SmoothBoolImage(bool[,] image, int windowSize)
        {
            int height = image.GetLength(0);
            int width = image.GetLength(1);
            int halfWindow = windowSize / 2;

            // Новый массив для сглаженного изображения
            bool[,] smoothedImage = new bool[height, width];

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    int trueCount = 0;
                    int totalCount = 0;

                    // Проходим по окну вокруг текущего пикселя
                    for (int offsetY = -halfWindow; offsetY <= halfWindow; offsetY++)
                    {
                        for (int offsetX = -halfWindow; offsetX <= halfWindow; offsetX++)
                        {
                            int neighborY = y + offsetY;
                            int neighborX = x + offsetX;

                            // Проверяем, что соседний пиксель находится внутри изображения
                            if (neighborY >= 0 && neighborY < height && neighborX >= 0 && neighborX < width)
                            {
                                totalCount++;
                                if (image[neighborY, neighborX])
                                    trueCount++;
                            }
                        }
                    }

                    // Если большинство соседей равно true, текущий пиксель становится true
                    smoothedImage[y, x] = (trueCount > totalCount / 2);
                }
            }

            return smoothedImage;
        }


        public static bool[,] CropAndScaleBoolImage(bool[,] img, int targetWidth, int targetHeight)
        {
            int width = img.GetLength(0);
            int height = img.GetLength(1);

            // Инициализируем границы
            int left = width, right = 0, top = height, bottom = 0;

            // Поиск границ области с значениями true
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    if (img[x, y]) // Если найдено значение true
                    {
                        if (x < left) left = x;
                        if (x > right) right = x;
                        if (y < top) top = y;
                        if (y > bottom) bottom = y;
                    }
                }
            }

            // Проверка на случай, если все значения false
            if (left > right || top > bottom)
            {
                return new bool[targetWidth, targetHeight]; // Возвращаем пустой массив заданного размера
            }

            // Размеры обрезанной области
            int croppedWidth = right - left + 1;
            int croppedHeight = bottom - top + 1;

            // Вычисляем соотношение сторон
            double croppedAspect = (double)croppedWidth / croppedHeight;
            double targetAspect = (double)targetWidth / targetHeight;

            // Вычисляем размеры области, которая будет вписана в новый массив
            int scaledWidth, scaledHeight;
            if (croppedAspect > targetAspect)
            {
                // Обрезанная область шире, чем целевая
                scaledWidth = targetWidth;
                scaledHeight = (int)(targetWidth / croppedAspect);
            }
            else
            {
                // Обрезанная область выше, чем целевая
                scaledHeight = targetHeight;
                scaledWidth = (int)(targetHeight * croppedAspect);
            }

            // Создаем новый массив с размерами targetWidth x targetHeight
            bool[,] result = new bool[targetWidth, targetHeight];

            // Масштабируем содержимое, добавляя поля
            int xOffset = (targetWidth - scaledWidth) / 2;
            int yOffset = (targetHeight - scaledHeight) / 2;

            for (int y = 0; y < scaledHeight; y++)
            {
                for (int x = 0; x < scaledWidth; x++)
                {
                    // Вычисляем координаты исходного массива
                    int srcX = left + (x * croppedWidth) / scaledWidth;
                    int srcY = top + (y * croppedHeight) / scaledHeight;

                    // Переносим значение в масштабированную область
                    result[x + xOffset, y + yOffset] = img[srcX, srcY];
                }
            }

            return result;
        }


        int CountBlackStripesOnSecondaryDiagonal( int startRow, int startCol)
        {
            int count = 0; // Счетчик черных полос
            bool inStripe = false;

            int i = startRow;
            int j = startCol;

            while (i >= 0 && j < img.GetLength(1)) // Пока не вышли за пределы массива
            {
                if (img[i, j]) // Если текущий пиксель черный
                {
                    if (!inStripe) // Начало новой полосы
                    {
                        count++;
                        inStripe = true;
                    }
                }
                else
                {
                    inStripe = false; // Заканчиваем текущую полосу
                }

                i--; // Поднимаемся вверх
                j++; // Двигаемся вправо
            }

            return count;
        }
        int CountBlackStripesOnMainDiagonal( int startRow, int startCol)
        {
            int count = 0; // Счетчик черных полос
            bool inStripe = false;

            int i = startRow;
            int j = startCol;

            while (i < img.GetLength(0) && j < img.GetLength(1)) // Пока не вышли за пределы массива
            {
                if (img[i, j]) // Если текущий пиксель черный
                {
                    if (!inStripe) // Начало новой полосы
                    {
                        count++;
                        inStripe = true;
                    }
                }
                else
                {
                    inStripe = false; // Заканчиваем текущую полосу
                }

                i++; // Спускаемся вниз
                j++; // Двигаемся вправо
            }

            return count;
        }

        public void RotateImageRandomly()
        {
            // Размеры изображения
            int width = img.GetLength(0);
            int height = img.GetLength(1);

            // Центр изображения
            int centerX = width / 2;
            int centerY = height / 2;

            // Случайный угол в диапазоне -15...15 градусов
            Random random = new Random();
            double rotationAngleDegrees = random.NextDouble() * 20 - 10; // [-15, 15]
            double rotationAngleRadians = rotationAngleDegrees * Math.PI / 180;

            // Новый массив для хранения повернутого изображения
            bool[,] rotatedImg = new bool[width, height];

            // Проходим по каждому пикселю результирующего изображения
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    // Смещаем координаты так, чтобы центр был в (0, 0)
                    int dx = x - centerX;
                    int dy = y - centerY;

                    // Обратное вращение для вычисления исходной позиции
                    int sourceX = (int)(dx * Math.Cos(-rotationAngleRadians) - dy * Math.Sin(-rotationAngleRadians)) + centerX;
                    int sourceY = (int)(dx * Math.Sin(-rotationAngleRadians) + dy * Math.Cos(-rotationAngleRadians)) + centerY;

                    // Проверяем, находится ли исходная позиция в пределах изображения
                    if (sourceX >= 0 && sourceX < width && sourceY >= 0 && sourceY < height)
                    {
                        // Копируем значение пикселя
                        rotatedImg[x, y] = img[sourceX, sourceY];
                    }
                    else
                    {
                        // Пиксели за пределами изображения остаются пустыми (false)
                        rotatedImg[x, y] = false;
                    }
                }
            }

            // Заменяем старое изображение на повернутое
            img = rotatedImg;
        }

        public Sample GenerateFigure(bool parallel)
        {
            generate_figure();
            RotateImageRandomly();




            img = CropAndScaleBoolImage(img, 200, 200);
            img = SmoothBoolImage(img, 3);


            double[] input = new double[400];
            for (int i = 0; i < 400; i++)
                input[i] = 0;

            FigureType type = currentFigure;

            // Подсчитываем переходы по строкам
            for (int i = 0; i < 200; i++)
            {
                bool inStripe = false;
                for (int j = 0; j < 200; j++) // Проходим по всем пикселям строки
                {
                    if (img[i, j]) // Если пиксель черный
                    {
                        if (!inStripe) // Начало новой полосы
                        {
                            input[i] += 1; // Увеличиваем счетчик пересеченных полос по строкам
                            inStripe = true;
                        }
                    }
                    else
                    {
                        inStripe = false; // Заканчиваем полосу
                    }
                }
            }

            // Подсчитываем пересеченные черные полосы по столбцам
            for (int j = 0; j < 200; j++)
            {
                bool inStripe = false;
                for (int i = 0; i < 200; i++) // Проходим по всем пикселям столбца
                {
                    if (img[i, j]) // Если пиксель черный
                    {
                        if (!inStripe) // Начало новой полосы
                        {
                            input[200 + j] += 1; // Увеличиваем счетчик пересеченных полос по столбцам
                            inStripe = true;
                        }
                    }
                    else
                    {
                        inStripe = false; // Заканчиваем полосу
                    }
                }
            }

/*            if (parallel)
            {
                // Создаем задачи для каждого цикла
                Task task1 = Task.Run(() =>
                {
                    for (int i = 0; i < 200; i++)
                    {
                        input[400 + i] = CountBlackStripesOnSecondaryDiagonal( 199, 199 - i);
                    }
                });

                Task task2 = Task.Run(() =>
                {
                    for (int i = 1; i < 200; i++)
                    {
                        input[600 + i] = CountBlackStripesOnSecondaryDiagonal( 199 - i, 0);
                    }
                });

*//*                Task task3 = Task.Run(() =>
                {
                    for (int i = 0; i < 200; i++)
                    {
                        input[800 + i] = CountBlackStripesOnMainDiagonal( 0 + i, 0);
                    }
                });

                Task task4 = Task.Run(() =>
                {
                    for (int i = 1; i < 200; i++)
                    {
                        input[1000 + i] = CountBlackStripesOnMainDiagonal( 199, 0 + i);
                    }
                });
*//*
                // Ожидаем завершения всех потоков
                //Task.WaitAll(task1, task2, task3, task4);
                Task.WaitAll(task1, task2);
            }
            else
            {
                for (int i = 0; i < 200; i++)
                {
                    input[400 + i] = CountBlackStripesOnSecondaryDiagonal(199, 199 - i);
                }
                for (int i = 1; i < 200; i++)
                {
                    input[600 + i] = CountBlackStripesOnSecondaryDiagonal(199 - i, 0);
                }

                for (int i = 0; i < 200; i++)
                {
                    input[800 + i] = CountBlackStripesOnMainDiagonal(0 + i, 0);
                }
                for (int i = 1; i < 200; i++)
                {
                    input[1000 + i] = CountBlackStripesOnMainDiagonal(199, 0 + i);
                }
            }

*/
                /*            string filename = "image.json";
                            string path = $"C:\\Users\\Ly4aznik\\Desktop\\WebData\\{filename}";

                            var data = new
                            {
                                image = img,
                                input = input,
                            };

                            string json = JsonConvert.SerializeObject(data, Formatting.Indented);
                            File.WriteAllText(path, json);
                */

                return new Sample(input, FigureCount, type);
        }
        private Point GetLeftUpperPoint()
        {
            int x = 100 - FigureSize / 2 + rand.Next(-FigureSizeGitter / 2, FigureSizeGitter / 2);
            int y = 100 - FigureSize / 2 + rand.Next(-FigureSizeGitter / 2, FigureSizeGitter / 2);
            return new Point(x,y);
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
       
        public void get_random_figure()
        {
            ClearImage();
            int type = rand.Next(0, 6);
            switch (type)
            {
/*                case 0:
                    create_sin();
                    break;
                case 1:
                    create_rectangle();
                    break;
                case 2:
                    create_triangle();
                    break;
                default:
                case 3:
                    create_circle();
                    break;
*/
                case 0:
                    create_hyundai();
                    break;
                case 1:
                    create_mercedes();
                    break;
                case 2:
                    create_opel();
                    break;
                case 3:
                    create_volkswagen();
                    break;
                case 4:
                    create_mazda();
                    break;
                case 5:
                    create_toyota();
                    break;
                case 6:
                    create_lexus();
                    break;
                default:
                    create_volkswagen();
                    break;
            }
        }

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
                img[x, y] = true;
                img[x - 1, y - 1] = true;
                img[x - 1, y] = true;
                img[x - 1, y + 1] = true;
                img[x, y - 1] = true;
                img[x, y] = true;
                img[x, y + 1] = true;
                img[x + 1, y - 1] = true;
                img[x + 1, y] = true;
                img[x + 1, y + 1] = true;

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

        private void DrawEllipse(int centerX, int centerY, int radiusX, int radiusY)
        {
            for (double angle = 0; angle < 2 * Math.PI; angle += 0.01)
            {
                int x = (int)(centerX + radiusX * Math.Cos(angle));
                int y = (int)(centerY + radiusY * Math.Sin(angle));
                img[x-1, y-1] = true;
                img[x-1, y] = true;
                img[x-1, y+1] = true;
                img[x, y-1] = true;
                img[x, y] = true;
                img[x, y+1] = true;
                img[x+1, y-1] = true;
                img[x+1, y] = true;
                img[x+1, y+1] = true;
                img[x, y] = true;
            }
        }


        private void DrawLineOnEllipse(int centerX, int centerY, int radiusX, int radiusY, double startAngle, double endAngle)
        {
            // Вычисляем начальную и конечную точки на эллипсе
            int startX = (int)(centerX + radiusX * Math.Cos(startAngle));
            int startY = (int)(centerY + radiusY * Math.Sin(startAngle));
            int endX = (int)(centerX + radiusX * Math.Cos(endAngle));
            int endY = (int)(centerY + radiusY * Math.Sin(endAngle));

            // Рисуем линию между этими точками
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
            // Рисуем внешнюю часть эллипса
            DrawEllipse(centerX, centerY, outerEllipseWidth, outerEllipseHeight);


            DrawLineOnEllipse(centerX, centerY, outerEllipseWidth, outerEllipseHeight,  -Math.PI/4, Math.PI / 2.5);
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
            // Рисуем внешнюю часть эллипса
            DrawEllipse(centerX, centerY, outerEllipseWidth, outerEllipseHeight);

            int endX_1 = (int)(centerX + outerEllipseWidth * Math.Cos(11 * Math.PI / 6) - outerEllipseWidth / 1.5);
            int endY_1 = (int)(centerY + outerEllipseHeight * Math.Sin(11 * Math.PI / 6) + outerEllipseHeight / 3);

            int endX_2 = (int)(centerX + outerEllipseWidth * Math.Cos(5 * Math.PI / 6) + outerEllipseWidth/1.5);
            int endY_2 = (int)(centerY + outerEllipseHeight * Math.Sin(5 *Math.PI / 6) - outerEllipseHeight/3);

            // Рисуем линию между этими точками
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
                img[x, y] = true;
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
            // Рисуем внешнюю часть эллипса
            DrawEllipse(centerX, centerY, outerEllipseWidth, outerEllipseHeight);

            int endX_1 = (int)(centerX + outerEllipseWidth * Math.Cos(Math.PI / 6));
            int endY_1 = (int)(centerY + outerEllipseHeight * Math.Sin(Math.PI / 6));

            int endX_2 = (int)(centerX + outerEllipseWidth * Math.Cos(-Math.PI / 2));
            int endY_2 = (int)(centerY + outerEllipseHeight * Math.Sin(-Math.PI / 2));
            
            int endX_3 = (int)(centerX + outerEllipseWidth * Math.Cos(5 * Math.PI / 6));
            int endY_3 = (int)(centerY + outerEllipseHeight * Math.Sin(5 * Math.PI / 6));

            // Рисуем линию между этими точками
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
            // Рисуем внешнюю часть эллипса
            DrawEllipse(centerX, centerY, outerEllipseWidth, outerEllipseHeight);

            // Рисуем букву V
            int endX_1 = (int)(centerX + outerEllipseWidth * Math.Cos(-7 * Math.PI / 12));
            int endY_1 = (int)(centerY + outerEllipseHeight * Math.Sin(-7 * Math.PI / 12));

            int endX_2 = (int)(centerX + outerEllipseWidth * Math.Cos(-5 * Math.PI / 12));
            int endY_2 = (int)(centerY + outerEllipseHeight * Math.Sin(-5 * Math.PI / 12));

            // Рисуем линию между этими точками
            Bresenham(centerX, centerY, endX_1, endY_1);
            Bresenham(centerX, centerY, endX_2, endY_2);

            // Рисуем букву W
            int endX_3 = (int)(centerX + outerEllipseWidth * Math.Cos(5 * Math.PI / 12));
            int endY_3 = (int)(centerY + outerEllipseHeight * Math.Sin(5 * Math.PI / 12));

            int endX_4 = (int)(centerX + outerEllipseWidth * Math.Cos(7 * Math.PI / 12));
            int endY_4 = (int)(centerY + outerEllipseHeight * Math.Sin(7 * Math.PI / 12));

            Bresenham(centerX, centerY, endX_3, endY_3);
            Bresenham(centerX, centerY, endX_4, endY_4);

            int endX_5 = (int)(centerX + outerEllipseWidth * Math.Cos(-Math.PI/4));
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
            // Рисуем внешнюю часть эллипса
            DrawEllipse(centerX, centerY, outerEllipseWidth, outerEllipseHeight);

            // Рисуем букву V
            int endX_1 = (int)(centerX + outerEllipseWidth * Math.Cos(-Math.PI / 6));
            int endY_1 = (int)(centerY + outerEllipseHeight * Math.Sin(-Math.PI / 6));

            int endX_2 = (int)(centerX + outerEllipseWidth * Math.Cos(-5 * Math.PI / 6));
            int endY_2 = (int)(centerY + outerEllipseHeight * Math.Sin(-5 * Math.PI / 6));

            // Рисуем линию между этими точками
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
            // Рисуем внешнюю часть эллипса
            DrawEllipse(centerX, centerY, outerEllipseWidth, outerEllipseHeight);
            DrawEllipse(centerX, centerY - outerEllipseHeight / 2, (int)(outerEllipseWidth/1.25), (int)(outerEllipseHeight/2.4));
            DrawEllipse(centerX, centerY, outerEllipseWidth/4, outerEllipseHeight);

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
            // Рисуем внешнюю часть эллипса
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
            switch (type)
            {
/*                case FigureType.Rectangle : create_rectangle(); break;
                case FigureType.Triangle  : create_triangle(); break;
                case FigureType.Circle    : create_circle(); break;
                case FigureType.Sinusiod  : create_sin(); break;
*/                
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
        /// <returns></returns>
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
