using AForge.Imaging.Filters;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;


namespace AForge.WindowsForms
{
    internal class Settings
    {
        private int _border = 20;
        public int border
        {
            get
            {
                return _border;
            }
            set
            {
                if ((value > 0) && (value < height / 3))
                {
                    _border = value;
                    if (top > 2 * _border) top = 2 * _border;
                    if (left > 2 * _border) left = 2 * _border;
                }
            }
        }

        public int width = 640;
        public int height = 640;

        public NeuralNetwork1.BaseNetwork neuralNetwork;
        public enum FigureType : byte { Hyundai = 0, Mercedes, Opel, Volkswagen, Mazda, Toyota, Lexus, Undef };


        /// <summary>
        /// Размер сетки для сенсоров по горизонтали
        /// </summary>
        public int blocksCount = 10;

        /// <summary>
        /// Желаемый размер изображения до обработки
        /// </summary>
        public Size orignalDesiredSize = new Size(500, 500);
        /// <summary>
        /// Желаемый размер изображения после обработки
        /// </summary>
        public Size processedDesiredSize = new Size(500, 500);

        public int margin = 10;
        public int top = 40;
        public int left = 40;

        /// <summary>
        /// Второй этап обработки
        /// </summary>
        public bool processImg = false;

        /// <summary>
        /// Порог при отсечении по цвету 
        /// </summary>
        public byte threshold = 120;
        public float differenceLim = 0.15f;

        public void incTop() { if (top < 2 * _border) ++top; }
        public void decTop() { if (top > 0) --top; }
        public void incLeft() { if (left < 2 * _border) ++left; }
        public void decLeft() { if (left > 0) --left; }
    }

    internal class MagicEye
    {
        /// <summary>
        /// Обработанное изображение
        /// </summary>
        public Bitmap processed;
        /// <summary>
        /// Оригинальное изображение после обработки
        /// </summary>
        public Bitmap original;

        /// <summary>
        /// Класс настроек
        /// </summary>
        public Settings settings = new Settings();


        public MagicEye()
        {
        }

        public bool ProcessImage(Bitmap bitmap)
        {
            // На вход поступает необработанное изображение с веб-камеры

            //  Минимальная сторона изображения (обычно это высота)
            if (bitmap.Height > bitmap.Width)
                throw new Exception("К такой забавной камере меня жизнь не готовила!");
            //  Можно было, конечено, и не кидаться эксепшенами в истерике, но идите и купите себе нормальную камеру!
            int side = bitmap.Height;

            //  Отпиливаем границы, но не более половины изображения
            if (side < 4 * settings.border) settings.border = side / 4;
            side -= 2 * settings.border;
            
            //  Мы сейчас занимаемся тем, что красиво оформляем входной кадр, чтобы вывести его на форму
            Rectangle cropRect = new Rectangle((bitmap.Width - bitmap.Height) / 2 + settings.left + settings.border, settings.top + settings.border, side, side);
            
            //  Тут создаём новый битмапчик, который будет исходным изображением
            original = new Bitmap(cropRect.Width, cropRect.Height);

            //  Объект для рисования создаём
            Graphics g = Graphics.FromImage(original);
            
            g.DrawImage(bitmap, new Rectangle(0, 0, original.Width, original.Height), cropRect, GraphicsUnit.Pixel);
            Pen p = new Pen(Color.Red);
            p.Width = 1;

            //  Теперь всю эту муть пилим в обработанное изображение
            AForge.Imaging.Filters.Grayscale grayFilter = new AForge.Imaging.Filters.Grayscale(0.2125, 0.7154, 0.0721);
            var uProcessed = grayFilter.Apply(AForge.Imaging.UnmanagedImage.FromManagedImage(original));

            
            int blockWidth = original.Width / settings.blocksCount;
            int blockHeight = original.Height / settings.blocksCount;
            for (int r = 0; r < settings.blocksCount; ++r)
                for (int c = 0; c < settings.blocksCount; ++c)
                {
                    //  Тут ещё обработку сделать
                    g.DrawRectangle(p, new Rectangle(c * blockWidth, r * blockHeight, blockWidth, blockHeight));
                }


            //  Масштабируем изображение до 500x500 - этого достаточно
            AForge.Imaging.Filters.ResizeBilinear scaleFilter = new AForge.Imaging.Filters.ResizeBilinear(settings.orignalDesiredSize.Width, settings.orignalDesiredSize.Height);
            uProcessed = scaleFilter.Apply(uProcessed);
            original = scaleFilter.Apply(original);
            g = Graphics.FromImage(original);
            //  Пороговый фильтр применяем. Величина порога берётся из настроек, и меняется на форме
            AForge.Imaging.Filters.BradleyLocalThresholding threshldFilter = new AForge.Imaging.Filters.BradleyLocalThresholding();
            threshldFilter.PixelBrightnessDifferenceLimit = settings.differenceLim;
            threshldFilter.ApplyInPlace(uProcessed);


            if (settings.processImg)
            {

                //string info = processSample(ref uProcessed);
                //string info = processSampleAuto(ref uProcessed);
                string info = cropWhiteBordersWithAspectRatio(ref uProcessed);
                Font f = new Font(FontFamily.GenericSansSerif, 20);
                g.DrawString(info, f, Brushes.Black, 30, 30);
            }

            //  Получить значения сенсоров из обработанного изображения размера 100x100

            //  Можно вывести информацию на изображение!
            //Font f = new Font(FontFamily.GenericSansSerif, 10);
            //for (int r = 0; r < 4; ++r)
            //    for (int c = 0; c < 4; ++c)
            //        if (currentDeskState[r * 4 + c] >= 1 && currentDeskState[r * 4 + c] <= 16)
            //        {
            //            int num = 1 << currentDeskState[r * 4 + c];
            //            
            //        }


            processed = uProcessed.ToManagedImage();

            return true;
        }

        /// <summary>
        /// Обработка одного сэмпла
        /// </summary>
        /// <param name="index"></param>
        private string processSample(ref Imaging.UnmanagedImage unmanaged)
        {
            string rez = "Обработка";

            ///  Инвертируем изображение
            AForge.Imaging.Filters.Invert InvertFilter = new AForge.Imaging.Filters.Invert();
            InvertFilter.ApplyInPlace(unmanaged);

            ///    Создаём BlobCounter, выдёргиваем самый большой кусок, масштабируем, пересечение и сохраняем
            ///    изображение в эксклюзивном использовании
            AForge.Imaging.BlobCounterBase bc = new AForge.Imaging.BlobCounter();

            bc.FilterBlobs = true;
            bc.MinWidth = 3;
            bc.MinHeight = 3;
            // Упорядочиваем по размеру
            bc.ObjectsOrder = AForge.Imaging.ObjectsOrder.Size;
            // Обрабатываем картинку
            
            bc.ProcessImage(unmanaged);

            Rectangle[] rects = bc.GetObjectsRectangles();
            rez = "Насчитали " + rects.Length.ToString() + " прямоугольников!";
            //if (rects.Length == 0)
            //{
            //    finalPics[r, c] = AForge.Imaging.UnmanagedImage.FromManagedImage(new Bitmap(100, 100));
            //    return 0;
            //}

            // К сожалению, код с использованием подсчёта blob'ов не работает, поэтому просто высчитываем максимальное покрытие
            // для всех блобов - для нескольких цифр, к примеру, 16, можем получить две области - отдельно для 1, и отдельно для 6.
            // Строим оболочку, включающую все блоки. Решение плохое, требуется доработка
            int lx = unmanaged.Width;
            int ly = unmanaged.Height;
            int rx = 0;
            int ry = 0;
            for (int i = 0; i < rects.Length; ++i)
            {
                if (lx > rects[i].X) lx = rects[i].X;
                if (ly > rects[i].Y) ly = rects[i].Y;
                if (rx < rects[i].X + rects[i].Width) rx = rects[i].X + rects[i].Width;
                if (ry < rects[i].Y + rects[i].Height) ry = rects[i].Y + rects[i].Height;
            }

            // Обрезаем края, оставляя только центральные блобчики
            AForge.Imaging.Filters.Crop cropFilter = new AForge.Imaging.Filters.Crop(new Rectangle(lx, ly, rx - lx, ry - ly));
            unmanaged = cropFilter.Apply(unmanaged);

            //  Масштабируем до 200x200
            AForge.Imaging.Filters.ResizeBilinear scaleFilter = new AForge.Imaging.Filters.ResizeBilinear(200, 200);
            unmanaged = scaleFilter.Apply(unmanaged);

            return rez;
        }

        int CountBlackStripesOnSecondaryDiagonal(int startRow, int startCol, ref Imaging.UnmanagedImage unmanaged)
        {
            int count = 0; // Счетчик черных полос
            bool inStripe = false;

            int i = startRow;
            int j = startCol;



            while (i >= 0 && j < 200) // Пока не вышли за пределы массива
            {
                var pixel = unmanaged.GetPixel(i, j);
                double isBlack = (pixel.R < 128 && pixel.G < 128 && pixel.B < 128) ? 1.0 : 0.0;

                if (isBlack == 1.0) // Если текущий пиксель черный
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
        int CountBlackStripesOnMainDiagonal(int startRow, int startCol, ref Imaging.UnmanagedImage unmanaged)
        {
            int count = 0; // Счетчик черных полос
            bool inStripe = false;

            int i = startRow;
            int j = startCol;



            while (i < 200 && j < 200) // Пока не вышли за пределы массива
            {
                var pixel = unmanaged.GetPixel(i, j);
                double isBlack = (pixel.R < 128 && pixel.G < 128 && pixel.B < 128) ? 1.0 : 0.0;

                if (isBlack == 1.0) // Если текущий пиксель черный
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

        private string cropWhiteBordersWithAspectRatio(ref Imaging.UnmanagedImage unmanaged)
        {
            string rez = "Обработка";

            // Определяем цветовой диапазон для белого фона
            byte whiteThreshold = 200; // Порог для белого цвета (пиксели с яркостью > 200 считаются белыми)

            // Найдем границы области без белого
            int left = unmanaged.Width, right = 0, top = unmanaged.Height, bottom = 0;

            for (int y = settings.border; y < unmanaged.Height - settings.border; y++)
            {
                for (int x = settings.border; x < unmanaged.Width - settings.border; x++)
                {
                    Color pixel = unmanaged.GetPixel(x, y);

                    // Проверяем, что пиксель не белый
                    if (pixel.R < whiteThreshold || pixel.G < whiteThreshold || pixel.B < whiteThreshold)
                    {
                        if (x < left) left = x;
                        if (x > right) right = x;
                        if (y < top) top = y;
                        if (y > bottom) bottom = y;
                    }
                }
            }

            // Проверка, если всё изображение белое
            if (right <= left || bottom <= top)
            {
                return "Изображение полностью белое.";
            }

            // Рассчитаем пропорциональную область обрезки
            int width = right - left + 1;
            int height = bottom - top + 1;

            // Сохранение пропорций
            float aspectRatio = (float)unmanaged.Width / unmanaged.Height;

            if ((float)width / height > aspectRatio)
            {
                // Изображение шире - корректируем высоту
                int newHeight = (int)(width / aspectRatio);
                int centerY = top + height / 2;
                top = System.Math.Max(0, centerY - newHeight / 2);
                bottom = System.Math.Min(unmanaged.Height, centerY + newHeight / 2);
            }
            else
            {
                // Изображение выше - корректируем ширину
                int newWidth = (int)(height * aspectRatio);
                int centerX = left + width / 2;
                left = System.Math.Max(0, centerX - newWidth / 2);
                right = System.Math.Min(unmanaged.Width, centerX + newWidth / 2);
            }

            // Применяем обрезку
            Crop cropFilter = new Crop(new Rectangle(left, top, right - left, bottom - top));
            unmanaged = cropFilter.Apply(unmanaged);


            AForge.Imaging.Filters.ResizeBilinear scaleFilter = new AForge.Imaging.Filters.ResizeBilinear(200, 200);
            unmanaged = scaleFilter.Apply(unmanaged);





            double[] input = new double[400];
            // Подсчитываем пересеченные черные полосы по столбцам
            for (int i = 0; i < 200; i++)
            {
                bool inStripe = false;
                for (int j = 0; j < 200; j++) // Проходим по всем пикселям строки
                {
                    var pixel = unmanaged.GetPixel(i, j);
                    double isBlack = (pixel.R < 128 && pixel.G < 128 && pixel.B < 128) ? 1.0 : 0.0;


                    if (isBlack == 1.0) // Если пиксель черный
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
                    var pixel = unmanaged.GetPixel(i, j);
                    double isBlack = (pixel.R < 128 && pixel.G < 128 && pixel.B < 128) ? 1.0 : 0.0;

                    if (isBlack == 1.0) // Если пиксель черный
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


            AForge.Imaging.Filters.Invert invertFilter = new AForge.Imaging.Filters.Invert();
            invertFilter.ApplyInPlace(unmanaged);




            // Обрабатываем данные с помощью нейросети
            double[] output = settings.neuralNetwork.Compute(input);

            // Получаем названия классов из перечисления FigureType
            string[] classNames = Enum.GetNames(typeof(NeuralNetwork1.FigureType));

/*            // Форматируем вывод нейросети
            rez = "Результат работы сети:\n" + string.Join("\n", output.Select((value, index) => $"{classNames[index]}: {value:F3}"));
*/

            // Объединяем значения и индексы для сортировки
            var topResults = output
                .Select((value, index) => new { ClassName = classNames[index], Value = value })
                .OrderByDescending(x => x.Value) // Сортируем по убыванию
                .Take(3) // Берем топ-3 результата
                .Select(x => $"{x.ClassName}: {x.Value:F3}"); // Форматируем строки

            // Формируем финальный результат
            rez = "Топ-3 результата сети:\n" + string.Join("\n", topResults);

            /*            int maxIndex = output.ToList().IndexOf(output.Max());

                        // Получаем название класса с максимальным значением
                        string[] classNames = Enum.GetNames(typeof(NeuralNetwork1.FigureType));
                        string predictedClass = classNames[maxIndex];

                        // Форматируем вывод нейросети
                        rez = $"Результат работы сети: {predictedClass}";
            */
            return rez;
        }

    }
}

