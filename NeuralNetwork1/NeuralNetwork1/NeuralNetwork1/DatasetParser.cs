using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Drawing;
using System.IO;

namespace NeuralNetwork1
{
    public class DatasetParser

    {
        public static SamplesSet ParseDataset_2(string datasetFolderPath, int inputSize, int classesCount)
        {
            var samples = new SamplesSet();

            if (!Directory.Exists(datasetFolderPath))
            {
                throw new DirectoryNotFoundException($"Папка с датасетом не найдена: {datasetFolderPath}");
            }

            // Перебираем все папки в datasetFolderPath (каждая папка - это класс)
            var classDirectories = Directory.GetDirectories(datasetFolderPath);

            foreach (var classDir in classDirectories)
            {
                // Определяем класс по имени папки
                string className = new DirectoryInfo(classDir).Name;
                int classIndex = ParseClassName(className); // Метод для получения индекса класса

                // Перебираем все изображения в папке
                var imageFiles = Directory.GetFiles(classDir, "*.jpg"); // Можно добавить другие форматы

                foreach (var imageFile in imageFiles)
                {
                    // Открываем изображение и конвертируем в формат массива данных
                    using (var bmp = new Bitmap(imageFile))
                    {
                        double[] inputValues = ImageToInputVector(bmp, inputSize);
                        // Создаем объект Sample и добавляем его в список
                        var sample = new Sample(inputValues, classesCount, (FigureType)classIndex);
                        samples.AddSample(sample);
                    }
                }
            }

            return samples;
        }

        public static SamplesSet ParseDataset(string datasetFolderPath, int inputSize, int classesCount)
        {
            var samples = new SamplesSet();

            if (!Directory.Exists(datasetFolderPath))
            {
                throw new DirectoryNotFoundException($"Папка с датасетом не найдена: {datasetFolderPath}");
            }

            // Перебираем все папки в datasetFolderPath (каждая папка - это класс)
            var classDirectories = Directory.GetDirectories(datasetFolderPath);

            // Распараллеливаем обработку папок
            Parallel.ForEach(classDirectories, (classDir) =>
            {
                // Определяем класс по имени папки
                string className = new DirectoryInfo(classDir).Name;
                int classIndex = ParseClassName(className); // Метод для получения индекса класса

                // Перебираем все изображения в папке
                var imageFiles = Directory.GetFiles(classDir, "*.jpg"); // Можно добавить другие форматы

                foreach (var imageFile in imageFiles)
                {
                    // Открываем изображение и конвертируем в формат массива данных
                    using (var bmp = new Bitmap(imageFile))
                    {
                        double[] inputValues = ImageToInputVector(bmp, inputSize);
                        // Создаем объект Sample и добавляем его в список
                        var sample = new Sample(inputValues, classesCount, (FigureType)classIndex);

                        // Важно: так как мы работаем в параллельной задаче, необходимо синхронизировать доступ
                        lock (samples) // Синхронизируем доступ к коллекции
                        {
                            samples.AddSample(sample);
                        }
                    }
                }
            });

            return samples;
        }

        private static readonly Dictionary<string, int> ClassNameToIndex = new Dictionary<string, int>
        {
            { "hyundai", 0 },
            { "lexus", 1 },
            { "mazda", 2 },
            { "mercedes", 3 },
            { "opel", 4 },
            { "skoda", 5 },
            { "toyota", 6 },
            { "volkswagen", 7 },
        };
        // Метод для парсинга имени папки в индекс класса

        private static int ParseClassName(string className)
        {
            if (ClassNameToIndex.TryGetValue(className, out int classIndex))
            {
                return classIndex;
            }
            else
            {
                throw new Exception($"Не удалось определить индекс класса по имени папки: {className}");
            }
        }
        // Метод для конвертации изображения в массив данных (вектор)
        private static double[] ImageToInputVector(Bitmap image, int inputSize)
        {
            // Преобразуем изображение в черно-белый формат и делаем его одноразмерным вектором
            var resizedImage = new Bitmap(image, new Size(inputSize, inputSize)); // Приводим к нужному размеру
            double[] inputVector = new double[inputSize * inputSize];

            for (int i = 0; i < inputSize; i++)
            {
                for (int j = 0; j < inputSize; j++)
                {
                    // Преобразуем каждый пиксель в значение от 0 до 1
                    Color pixelColor = resizedImage.GetPixel(i, j);
                    double grayValue = (pixelColor.R + pixelColor.G + pixelColor.B) / 3.0 / 255.0;
                    inputVector[i * inputSize + j] = grayValue;
                }
            }

            return inputVector;
        }
    }
}
