using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using AForge.Video;
using AForge.Video.DirectShow;
using System.Diagnostics;
using System.IO.Ports;
using System.IO;
using NeuralNetwork1;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace AForge.WindowsForms
{
    delegate void FormUpdateDelegate();


    public partial class MainForm : Form
    {
        /// <summary>
        /// Класс, реализующий всю логику работы
        /// </summary>
        private Controller controller = null;

        /// <summary>
        /// Событие для синхронизации таймера
        /// </summary>
        private AutoResetEvent evnt = new AutoResetEvent(false);

        /// <summary>
        /// Список устройств для снятия видео (веб-камер)
        /// </summary>
        private FilterInfoCollection videoDevicesList;

        /// <summary>
        /// Выбранное устройство для видео
        /// </summary>
        private IVideoSource videoSource;

        /// <summary>
        /// Таймер для измерения производительности (времени на обработку кадра)
        /// </summary>
        private Stopwatch sw = new Stopwatch();

        bool isTraining = false;

        /// <summary>
        /// Таймер для обновления объектов интерфейса
        /// </summary>
        System.Threading.Timer updateTmr;
        NeuralNetwork1.BaseNetwork autoRecognNetwork = new StudentNetwork(new[] { 400, 7 });
        private DateTime nextFrame = DateTime.Now;
        /// <summary>
        /// Функция обновления формы, тут же происходит анализ текущего этапа, и при необходимости переключение на следующий
        /// Вызывается автоматически - это плохо, надо по делегатам вообще-то
        /// </summary>
        private void UpdateFormFields()
        {
            //  Проверяем, вызвана ли функция из потока главной формы. Если нет - вызов через Invoke
            //  для синхронизации, и выход
            if (statusLabel.InvokeRequired)
            {
                this.Invoke(new FormUpdateDelegate(UpdateFormFields));
                //return;
            }

            sw.Stop();
            ticksLabel.Text = "Тики : " + sw.Elapsed.ToString();
            originalImageBox.Image = controller.GetOriginalImage();
            processedImgBox.Image = controller.GetProcessedImage();
        }

        /// <summary>
        /// Обёртка для обновления формы - перерисовки картинок, изменения состояния и прочего
        /// </summary>
        /// <param name="StateInfo"></param>
        public void Tick(object StateInfo)
        {
            UpdateFormFields();
            return;
        }

        public MainForm()
        {
            InitializeComponent();
            // Список камер получаем
            videoDevicesList = new FilterInfoCollection(FilterCategory.VideoInputDevice);
            foreach (FilterInfo videoDevice in videoDevicesList)
            {
                cmbVideoSource.Items.Add(videoDevice.Name);
            }
            if (cmbVideoSource.Items.Count > 0)
            {
                cmbVideoSource.SelectedIndex = 0;
            }
            else
            {
                MessageBox.Show("А нет у вас камеры!", "Ошибочка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            controller = new Controller(new FormUpdateDelegate(UpdateFormFields));

            controller.settings.neuralNetwork = autoRecognNetwork;

            string filename = "network_trained.json";
            string path = $"C:\\Users\\user\\Downloads\\RecognStudents\\{filename}";

            controller.settings.neuralNetwork = autoRecognNetwork.LoadFromFile(path);


            //            updateTmr = new System.Threading.Timer(Tick, evnt, 500, 100);
        }

        private void video_NewFrame(object sender, NewFrameEventArgs eventArgs)
        {
            if(DateTime.Now < nextFrame)
            {
                return;
            }
            nextFrame = DateTime.Now.AddSeconds(1);

            //  Время засекаем
            sw.Restart();

            //  Отправляем изображение на обработку, и выводим оригинал (с раскраской) и разрезанные изображения
            if(controller.Ready)
                
                #pragma warning disable CS4014 // Because this call is not awaited, execution of the current method continues before the call is completed
                controller.ProcessImage((Bitmap)eventArgs.Frame.Clone());
                #pragma warning restore CS4014 // Because this call is not awaited, execution of the current method continues before the call is completed

                //  Это выкинуть в отдельный поток!
                //  И отдать делегат? Или просто проверять значение переменной?
                //  Тут хрень какая-то

                //currentState = Stage.Thinking;
                //sage.solveState(processor.currentDeskState, 16, 7);
        }

        private void btnStart_Click(object sender, EventArgs e)
        {
            if (videoSource == null)
            {
                var vcd = new VideoCaptureDevice(videoDevicesList[cmbVideoSource.SelectedIndex].MonikerString);
                vcd.VideoResolution = vcd.VideoCapabilities[resolutionsBox.SelectedIndex];
                Debug.WriteLine(vcd.VideoCapabilities[1].FrameSize.ToString());
                Debug.WriteLine(resolutionsBox.SelectedIndex);
                videoSource = vcd;
                videoSource.NewFrame += new NewFrameEventHandler(video_NewFrame);
                videoSource.Start();
                StartButton.Text = "Стоп";
                controlPanel.Enabled = true;
                cmbVideoSource.Enabled = false;

            }
            else
            {
                videoSource.SignalToStop();
                if (videoSource != null && videoSource.IsRunning && originalImageBox.Image != null)
                {
                    originalImageBox.Image.Dispose();
                }
                videoSource = null;
                StartButton.Text = "Старт";
                controlPanel.Enabled = false;
                cmbVideoSource.Enabled = true;
            }
        }

        private void tresholdTrackBar_ValueChanged(object sender, EventArgs e)
        {
            controller.settings.threshold = (byte)tresholdTrackBar.Value;
            controller.settings.differenceLim = (float)tresholdTrackBar.Value/tresholdTrackBar.Maximum;
        }

        private void borderTrackBar_ValueChanged(object sender, EventArgs e)
        {
            controller.settings.border = borderTrackBar.Value;
        }

        private void marginTrackBar_ValueChanged(object sender, EventArgs e)
        {
            controller.settings.margin = marginTrackBar.Value;
        }

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (updateTmr != null)
                updateTmr.Dispose();

            //  Как-то надо ещё робота подождать, если он работает

            if (videoSource != null && videoSource.IsRunning)
            {
                videoSource.SignalToStop();
            }
        }

        private void MainForm_KeyDown(object sender, KeyEventArgs e)
        {
            switch(e.KeyCode)
            {
                case Keys.W: controller.settings.decTop(); Debug.WriteLine("Up!"); break;
                case Keys.S: controller.settings.incTop(); Debug.WriteLine("Down!"); break;
                case Keys.A: controller.settings.decLeft(); Debug.WriteLine("Left!"); break;
                case Keys.D: controller.settings.incLeft(); Debug.WriteLine("Right!"); break;
                case Keys.Q: controller.settings.border++; Debug.WriteLine("Plus!"); break;
                case Keys.E: controller.settings.border--; Debug.WriteLine("Minus!"); break;
            }
        }

        private void cmbVideoSource_SelectionChangeCommitted(object sender, EventArgs e)
        {
            var vcd = new VideoCaptureDevice(videoDevicesList[cmbVideoSource.SelectedIndex].MonikerString);
            resolutionsBox.Items.Clear();
            for (int i = 0; i < vcd.VideoCapabilities.Length; i++)
                resolutionsBox.Items.Add(vcd.VideoCapabilities[i].FrameSize.ToString());
            resolutionsBox.SelectedIndex = 0;
        }

        private void checkBox1_CheckedChanged(object sender, EventArgs e)
        {
            controller.settings.processImg = checkBox1.Checked;
        }

        private void ProcessButton_Click(object sender, EventArgs e)
        {

            string filename = "image.json";
            string path = $"C:\\Users\\Ly4aznik\\Desktop\\WebData\\{filename}";

            string json = File.ReadAllText(path);
            var data = JsonConvert.DeserializeObject<dynamic>(json);

            bool[,] img = data.image.ToObject<bool[,]>();
            double[] input_original = data.input.ToObject<double[]>();


            double[] input = new double[400];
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

            bool isCorrect = true;
            double epsilon = 1e-9;
            for (int i = 0; i < input_original.Length; i++)
            {
                if (System.Math.Abs(input[i] - input_original[i]) > epsilon)
                    isCorrect =  false;
            }


            if (isCorrect)
            {
                MessageBox.Show("Все верно!");
            }
            else
            {
                MessageBox.Show("Где то ошибка!");
            }


            


         

        }

        // ================== КНОПКА ОБУЧЕНИЯ ==================
        private void TrainButton_Click(object sender, EventArgs e)
        {
            if (isTraining)
            {
                MessageBox.Show("Обучение уже идёт!", "Внимание", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Запрашиваем параметры обучения
            int samplesPerClass = 500;
            int epochs = 100;

            var result = MessageBox.Show(
                $"Начать обучение?\n\n" +
                $"Образцов на класс: {samplesPerClass}\n" +
                $"Эпох: {epochs}\n" +
                $"Архитектура: [400 → 140 → 70 → 7]\n\n" +
                $"Это может занять несколько минут.",
                "Обучение нейросети",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (result != DialogResult.Yes) return;

            isTraining = true;
            TrainButton.Enabled = false;
            statusLabel.Text = "Статус: Обучение...";

            Console.WriteLine();
            Console.WriteLine("===========================================");
            Console.WriteLine("         НАЧАЛО ОБУЧЕНИЯ НЕЙРОСЕТИ         ");
            Console.WriteLine("===========================================");
            Console.WriteLine($"Время начала: {DateTime.Now}");
            Console.WriteLine($"Образцов на класс: {samplesPerClass}");
            Console.WriteLine($"Всего образцов: {samplesPerClass * 7}");
            Console.WriteLine($"Эпох: {epochs}");
            Console.WriteLine($"Архитектура: [400 → 140 → 70 → 7]");
            Console.WriteLine();

            // Запускаем обучение в отдельном потоке
            Task.Run(() => TrainNetwork(samplesPerClass, epochs));
        }

        private void TrainNetwork(int samplesPerClass, int epochs)
        {
            Stopwatch totalTime = Stopwatch.StartNew();

            try
            {
                // === 1. ГЕНЕРАЦИЯ ДАННЫХ С АУГМЕНТАЦИЕЙ ===
                Console.WriteLine("[ЭТАП 1/4] Генерация обучающей выборки с аугментацией...");

                GenerateImage generator = new GenerateImage();
                generator.FigureCount = 7;

                SamplesSet trainSet = new SamplesSet();
                SamplesSet testSet = new SamplesSet();

                string[] classNames = { "Hyundai", "Mercedes", "Opel", "Volkswagen", "Mazda", "Toyota", "Lexus" };

                for (int classIndex = 0; classIndex < 7; classIndex++)
                {
                    Console.WriteLine($"  Генерация класса [{classIndex}] {classNames[classIndex]}...");

                    // Обучающие образцы (80%) - С АУГМЕНТАЦИЕЙ
                    int trainCount = (int)(samplesPerClass * 0.8);
                    for (int i = 0; i < trainCount; i++)
                    {
                        // Используем аугментацию для разнообразия
                        trainSet.AddSample(GenerateSampleWithAugmentation(generator, (FigureType)classIndex));
                    }

                    // Тестовые образцы (20%) - без аугментации для честного теста
                    int testCount = samplesPerClass - trainCount;
                    for (int i = 0; i < testCount; i++)
                    {
                        testSet.AddSample(GenerateSample(generator, (FigureType)classIndex));
                    }
                }

                Console.WriteLine($"  Обучающая выборка: {trainSet.Count} образцов");
                Console.WriteLine($"  Тестовая выборка: {testSet.Count} образцов");
                Console.WriteLine();

                // === 2. СОЗДАНИЕ СЕТИ ===
                Console.WriteLine("[ЭТАП 2/4] Создание нейросети...");
                StudentNetwork network = new StudentNetwork(new int[] { 400, 140, 70, 7 });
                Console.WriteLine("  Сеть создана: [400 → 140 → 70 → 7]");
                Console.WriteLine();

                // === 3. ОБУЧЕНИЕ ===
                Console.WriteLine("[ЭТАП 3/4] Обучение...");
                Console.WriteLine("  Эпоха  |  Ошибка   |  Время");
                Console.WriteLine("  -------|-----------|--------");

                int lastReportedEpoch = 0;
                network.TrainProgress += (progress, error, time) =>
                {
                    int currentEpoch = (int)(progress * epochs);

                    // Выводим каждые 10 эпох или последнюю
                    if (currentEpoch % 10 == 0 && currentEpoch != lastReportedEpoch)
                    {
                        Console.WriteLine($"  {currentEpoch,5}  |  {error,9:F4}  |  {time.TotalSeconds:F1}с");
                        lastReportedEpoch = currentEpoch;
                    }

                    // Обновляем статус в форме
                    this.Invoke((Action)(() =>
                    {
                        statusLabel.Text = $"Обучение: {progress * 100:F0}% | Ошибка: {error:F4}";
                    }));
                };

                double finalError = network.TrainOnDataSet(trainSet, epochs, 0.001, false);

                Console.WriteLine($"  {epochs,5}  |  {finalError,9:F4}  |  ГОТОВО");
                Console.WriteLine();

                // === 4. ТЕСТИРОВАНИЕ ===
                Console.WriteLine("[ЭТАП 4/4] Тестирование на тестовой выборке...");

                Dictionary<FigureType, double> classAccuracies;
                double accuracy = testSet.TestNeuralNetwork(network, out classAccuracies);

                Console.WriteLine();
                Console.WriteLine($"  ОБЩАЯ ТОЧНОСТЬ: {accuracy * 100:F2}%");
                Console.WriteLine();
                Console.WriteLine("  Точность по классам:");
                foreach (var kvp in classAccuracies)
                {
                    int idx = (int)kvp.Key;
                    string name = idx < classNames.Length ? classNames[idx] : kvp.Key.ToString();
                    string bar = new string('█', (int)(kvp.Value * 20));
                    string empty = new string('░', 20 - (int)(kvp.Value * 20));
                    Console.WriteLine($"    {name,-12} [{bar}{empty}] {kvp.Value * 100:F1}%");
                }
                Console.WriteLine();

                // === СОХРАНЕНИЕ ===
                string savePath = "network_trained.json";
                network.SaveToFile(savePath);
                Console.WriteLine($"[OK] Модель сохранена: {savePath}");

                totalTime.Stop();
                Console.WriteLine();
                Console.WriteLine("===========================================");
                Console.WriteLine($"  ОБУЧЕНИЕ ЗАВЕРШЕНО за {totalTime.Elapsed.TotalSeconds:F1} секунд");
                Console.WriteLine("===========================================");
                Console.WriteLine();

                // Обновляем форму
                this.Invoke((Action)(() =>
                {
                    controller.settings.neuralNetwork = network;
                    statusLabel.Text = $"Статус: Обучено! Точность {accuracy * 100:F1}%";
                    TrainButton.Enabled = true;
                    isTraining = false;

                    MessageBox.Show(
                        $"Обучение завершено!\n\n" +
                        $"Точность: {accuracy * 100:F2}%\n" +
                        $"Время: {totalTime.Elapsed.TotalSeconds:F1} сек\n" +
                        $"Модель сохранена: {savePath}",
                        "Успех",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                }));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ERROR] Ошибка при обучении: {ex.Message}");
                Console.WriteLine(ex.StackTrace);

                this.Invoke((Action)(() =>
                {
                    statusLabel.Text = "Статус: Ошибка обучения";
                    TrainButton.Enabled = true;
                    isTraining = false;
                    MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }));
            }
        }

        private Sample GenerateSample(GenerateImage generator, FigureType figureType)
        {
            generator.generate_figure(figureType);

            double[] input = new double[400];
            for (int row = 0; row < 200; row++)
            {
                for (int col = 0; col < 200; col++)
                {
                    if (generator.img[row, col])
                    {
                        input[row] += 1;
                        input[200 + col] += 1;
                    }
                }
            }

            return new Sample(input, 7, figureType);
        }

        // === НОВОЕ: Генерация с аугментацией для более разнообразного обучения ===
        private Sample GenerateSampleWithAugmentation(GenerateImage generator, FigureType figureType)
        {
            // Случайные параметры для вариативности
            generator.FigureSizeGitter = rand.Next(30, 70);  // Разный разброс размера
            generator.FigureSize = rand.Next(80, 130);       // Разный базовый размер

            generator.generate_figure(figureType);

            // Иногда добавляем шум
            if (rand.NextDouble() > 0.6)
            {
                AddNoiseToImage(generator, rand.Next(1, 4));
            }

            // Иногда утолщаем линии
            if (rand.NextDouble() > 0.5)
            {
                DilateImage(generator);
            }

            double[] input = new double[400];
            for (int row = 0; row < 200; row++)
            {
                for (int col = 0; col < 200; col++)
                {
                    if (generator.img[row, col])
                    {
                        input[row] += 1;
                        input[200 + col] += 1;
                    }
                }
            }

            return new Sample(input, 7, figureType);
        }

        private Random rand = new Random();

        private void AddNoiseToImage(GenerateImage generator, int percent)
        {
            int noisePixels = (200 * 200 * percent) / 100;
            for (int i = 0; i < noisePixels; i++)
            {
                int x = rand.Next(5, 195);
                int y = rand.Next(5, 195);
                generator.img[x, y] = true;
            }
        }

        private void DilateImage(GenerateImage generator)
        {
            bool[,] newImg = new bool[200, 200];

            for (int i = 2; i < 198; i++)
            {
                for (int j = 2; j < 198; j++)
                {
                    if (generator.img[i, j])
                    {
                        for (int di = -1; di <= 1; di++)
                            for (int dj = -1; dj <= 1; dj++)
                                newImg[i + di, j + dj] = true;
                    }
                }
            }

            generator.img = newImg;
        }


    }
}
