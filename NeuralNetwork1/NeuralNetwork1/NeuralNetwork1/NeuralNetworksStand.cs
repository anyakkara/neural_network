using Accord.Neuro;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace NeuralNetwork1
{
    public partial class NeuralNetworksStand : Form
    {
        /// <summary>
        /// Генератор изображений (образов)
        /// </summary>
        GenerateImage generator = new GenerateImage();

        /// <summary>
        /// Текущая выбранная через селектор нейросеть
        /// </summary>
        public BaseNetwork Net
        {
            get
            {
                var selectedItem = (string) netTypeBox.SelectedItem;
                if (!networksCache.ContainsKey(selectedItem))
                    networksCache.Add(selectedItem, CreateNetwork(selectedItem));

                return networksCache[selectedItem];
            }
        }

        private readonly Dictionary<string, Func<int[], BaseNetwork>> networksFabric;
        private Dictionary<string, BaseNetwork> networksCache = new Dictionary<string, BaseNetwork>();

        /// <summary>
        /// Конструктор формы стенда для работы с сетями
        /// </summary>
        /// <param name="networksFabric">Словарь функций, создающих сети с заданной структурой</param>
        public NeuralNetworksStand(Dictionary<string, Func<int[], BaseNetwork>> networksFabric)
        {
            InitializeComponent();
            this.networksFabric = networksFabric;
            netTypeBox.Items.AddRange(this.networksFabric.Keys.Select(s => (object) s).ToArray());
            netTypeBox.SelectedIndex = 0;
            generator.FigureCount = (int) classCounter.Value;
            button3_Click(this, null);
            pictureBox1.Image = Properties.Resources.Title;
        }

        public void UpdateLearningInfo(double progress, double error, TimeSpan elapsedTime)
        {
            if (progressBar1.InvokeRequired)
            {
                progressBar1.Invoke(new TrainProgressHandler(UpdateLearningInfo), progress, error, elapsedTime);
                return;
            }

            StatusLabel.Text = "Ошибка: " + error;
            int progressPercent = (int) Math.Round(progress * 100);
            progressPercent = Math.Min(100, Math.Max(0, progressPercent));
            elapsedTimeLabel.Text = "Затраченное время : " + elapsedTime.Duration().ToString(@"hh\:mm\:ss\:ff");
            progressBar1.Value = progressPercent;
        }


        private void set_result(Sample figure)
        {
            label1.ForeColor = figure.Correct() ? Color.Green : Color.Red;

            label1.Text = "Распознано : " + figure.recognizedClass;

            //label8.Text = string.Join("\n", figure.Output.Select(d => d.ToString(CultureInfo.InvariantCulture)));
            label8.Text = string.Join("\n", figure.Output.Take(4).Select(d => d.ToString("F3", CultureInfo.InvariantCulture)));
            label12.Text = string.Join("\n", figure.Output.Skip(4).Select(d => d.ToString("F3", CultureInfo.InvariantCulture)));

            pictureBox1.Image = generator.GenBitmap();
            pictureBox1.Invalidate();

            string path = $"C:\\Users\\user\\Desktop\\intsyst\\neural\\{figure.actualClass}Sample.json";

            var data = new
            {
                input = figure.input,
                actualClass = figure.actualClass,
                recognizedClass = figure.recognizedClass,

            };

            string json = JsonConvert.SerializeObject(data, Formatting.Indented);
            File.WriteAllText(path, json);


        }

        private void pictureBox1_MouseClick(object sender, MouseEventArgs e)
        {
            Sample fig = generator.GenerateFigure(parallelCheckBox.Checked);

            Net.Predict(fig);

            set_result(fig);
        }

        private async Task<double> train_networkAsync(int training_size, int epoches, double acceptable_error,
            bool parallel = true)
        {
    
            //  Выключаем всё ненужное

            label1.ForeColor = Color.Red;
            groupBox1.Enabled = false;
            pictureBox1.Enabled = false;
            trainOneButton.Enabled = false;
            trainOneButton.Enabled = false;
            button1.Enabled = false;
            button2.Enabled = false;

            /*          string datasetFolderPath = "C:\\Users\\user\\Desktop\\intsyst\\neural\\dataset\Train\\";
                      int inputSize = 40;  // Например, размер 28x28 для изображений
                      int classesCount = 8; // Число классов (например, для 10 цифр)
                      Console.WriteLine("Загрузка данных");
                      SamplesSet samples = DatasetParser.ParseDataset(datasetFolderPath, inputSize, classesCount);
                      Console.WriteLine("Данные загружены");*/

            //  Создаём новую обучающую выборку
            SamplesSet samples = new SamplesSet();

            for (int i = 0; i < training_size; i++)
                samples.AddSample(generator.GenerateFigure(parallel));


            label1.Text = "Выполняется обучение...";
            try
            {
                //  Обучение запускаем асинхронно, чтобы не блокировать форму
                var curNet = Net;
                double f = await Task.Run(() => curNet.TrainOnDataSet(samples, epoches, acceptable_error, parallel));

                label1.Text = "Щелкните на картинку для теста нового образа";
                label1.ForeColor = Color.Green;
                groupBox1.Enabled = true;
                pictureBox1.Enabled = true;
                trainOneButton.Enabled = true;
                button1.Enabled = true;
                button2.Enabled = true;

                StatusLabel.Text = "Ошибка: " + f;
                StatusLabel.ForeColor = Color.Green;
                return f;
            }
            catch (Exception e)
            {
                label1.Text = $"Исключение: {e.Message}";
            }

            return 0;
        }

        private void button1_Click(object sender, EventArgs e)
        {
#pragma warning disable CS4014 // Because this call is not awaited, execution of the current method continues before the call is completed
            train_networkAsync((int) TrainingSizeCounter.Value, (int) EpochesCounter.Value,
                (100 - AccuracyCounter.Value) / 100.0, parallelCheckBox.Checked);
#pragma warning restore CS4014 // Because this call is not awaited, execution of the current method continues before the call is completed
        }

        private void button2_Click(object sender, EventArgs e)
        {
            Enabled = false;
            //  Тут просто тестирование новой выборки
            //  Создаём новую обучающую выборку
            SamplesSet samples = new SamplesSet();

            for (int i = 0; i < (int)TrainingSizeCounter.Value; i++)
                samples.AddSample(generator.GenerateFigure(parallelCheckBox.Checked));


            Dictionary<NeuralNetwork1.FigureType, double> classAccuracies = new Dictionary<NeuralNetwork1.FigureType, double>();
            double accuracy = samples.TestNeuralNetwork(Net, out classAccuracies);

            StatusLabel.Text = $"Точность на тестовой выборке : {accuracy * 100,5:F2}%";
            StatusLabel.ForeColor = accuracy * 100 >= AccuracyCounter.Value ? Color.Green : Color.Red;

            label8.Text = string.Join("\n",
                classAccuracies.Take(4).Select(kvp =>
                $"{kvp.Value * 100:F2}%"));

            label12.Text = string.Join("\n",
                classAccuracies.Skip(4).Select(kvp =>
                $"{kvp.Value * 100:F2}%"));




            Enabled = true;
        }

        private void button3_Click(object sender, EventArgs e)
        {
            //  Проверяем корректность задания структуры сети
            int[] structure = CurrentNetworkStructure();
/*            if (structure.Length < 2 || structure[0] != 400 ||
                structure[structure.Length - 1] != generator.FigureCount)
            {
                MessageBox.Show(
                    $"В сети должно быть более двух слоёв, первый слой должен содержать 400 нейронов, последний - ${generator.FigureCount}",
                    "Ошибка", MessageBoxButtons.OK);
                return;
            }
*/
            // Чистим старые подписки сетей
            foreach (var network in networksCache.Values)
                network.TrainProgress -= UpdateLearningInfo;
            // Пересоздаём все сети с новой структурой
            networksCache = networksCache.ToDictionary(oldNet => oldNet.Key, oldNet => CreateNetwork(oldNet.Key));
        }

        private int[] CurrentNetworkStructure()
        {
            return netStructureBox.Text.Split(';').Select(int.Parse).ToArray();
        }

        private void classCounter_ValueChanged(object sender, EventArgs e)
        {
            generator.FigureCount = (int) classCounter.Value;
            var vals = netStructureBox.Text.Split(';');
            if (!int.TryParse(vals.Last(), out _)) return;
            vals[vals.Length - 1] = classCounter.Value.ToString();
            netStructureBox.Text = vals.Aggregate((partialPhrase, word) => $"{partialPhrase};{word}");
        }

        private void btnTrainOne_Click(object sender, EventArgs e)
        {
            if (Net == null) return;
            Sample fig = generator.GenerateFigure(parallelCheckBox.Checked);
            pictureBox1.Image = generator.GenBitmap();
            pictureBox1.Invalidate();
            Net.Train(fig, 0.00005, parallelCheckBox.Checked);
            set_result(fig);
        }

        private BaseNetwork CreateNetwork(string networkName)
        {
            var network = networksFabric[networkName](CurrentNetworkStructure());
            network.TrainProgress += UpdateLearningInfo;
            return network;
        }

        private void recreateNetButton_MouseEnter(object sender, EventArgs e)
        {
            infoStatusLabel.Text = "Заново пересоздаёт сеть с указанными параметрами";
        }

        private void netTrainButton_MouseEnter(object sender, EventArgs e)
        {
            infoStatusLabel.Text = "Обучить нейросеть с указанными параметрами";
        }

        private void testNetButton_MouseEnter(object sender, EventArgs e)
        {
            infoStatusLabel.Text = "Тестировать нейросеть на тестовой выборке такого же размера";
        }

        private void button1_Click_1(object sender, EventArgs e)
        {
            if (Net == null) return;
            var curNet = Net;
            string filename = "network.json";
            string path = $"C:\\Users\\user\\Desktop\\intsyst\\neural\\{filename}";

            // Сохраняем сеть в файл
            curNet.SaveToFile(path);

            // Отображаем полный путь в label1
            label1.Text = "Сеть сохранена в " + filename;
        }

        private void button2_Click_1(object sender, EventArgs e)
        {
            if (Net == null) return;

            string filename = "network.json";
            string path = $"C:\\Users\\user\\Desktop\\intsyst\\neural\\{filename}";

            if (!networksCache.ContainsKey("Студентческий персептрон"))
                networksCache.Add("Студентческий персептрон", CreateNetwork("Студентческий персептрон"));

            networksCache["Студентческий персептрон"] = networksCache["Студентческий персептрон"].LoadFromFile(path);
            networksCache["Студентческий персептрон"].TrainProgress += UpdateLearningInfo;

            label1.Text = "Сеть загружена из " + filename;

        }
    }
}