using OxyPlot;                  // Библиотека для построения графиков
using OxyPlot.Axes;            // Классы для осей графиков
using OxyPlot.Legends;
using OxyPlot.Series;          // Классы для серий данных (линии, точки)
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;          // Основные классы WPF
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;
using System.Windows.Navigation;
using System.Windows.Shapes;
using static System.Net.Mime.MediaTypeNames;

namespace nelmod
{
    /// Главное окно приложения для решения уравнения конвекции
    /// Уравнение конвекции: ∂u/∂t + c * ∂u/∂x = 0
    /// где u - переносимая величина, c - скорость переноса
    public partial class MainWindow : Window
    {

        // Модель данных для второго графика (показывает начальное и конечное распределение)
        public PlotModel Model2 { get; } = new PlotModel { Title = "Начальное и конечное распределение" };

        // Массивы для хранения данных графиков
        private double[] xData;        // Координаты по оси X (пространственная сетка)
        private double[] initialData;  // Начальное распределение величины u
        private double[] finalData;    // Конечное распределение после моделирования
        private double[] analyticData;
        private bool isDataCalculated = false;



        /// Конструктор главного окна
        public MainWindow()
        {
            // Настройка легенды
            var legend = new Legend
            {
                LegendTitle = "Легенда",
                LegendPosition = LegendPosition.LeftBottom,
                LegendOrientation = LegendOrientation.Horizontal,
                LegendBackground = OxyColor.FromArgb(220, 255, 255, 255),
                LegendBorder = OxyColors.Gray,
                LegendBorderThickness = 1,
                LegendFontSize = 12,
                LegendSymbolLength = 24
            };

            Model2.Legends.Add(legend);

            // Инициализация компонентов XAML (кнопок, текстовых полей и т.д.)
            InitializeComponent();
            Metod.Items.Add("Метод Лакса-Вендроффа");
            Metod.Items.Add("Схема с разностью вперед");
            Metod.Items.Add("Схема с центральной разностью");
            Metod.Items.Add("Схема Лакса");

            Metod.SelectedItem = "Метод Лакса-Вендроффа";

            // Установка DataContext для привязки данных в XAML
            // Model2 будет доступен из XAML разметки
            DataContext = this;



            // Создание пустых графиков при запуске приложения
            ConfigureEmptyModels();
        }


        /// Настройка пустых моделей графиков (при запуске или очистке)
        private void ConfigureEmptyModels()
        {


            // Очистка всех серий данных и осей на графике
            Model2.Series.Clear();
            Model2.Axes.Clear();


            // Настройка осей для графика (Model2)
            Model2.Axes.Add(new LinearAxis
            {
                Position = AxisPosition.Bottom,
                Title = "Координата x",
                Minimum = 0,
                Maximum = 2,
                MajorGridlineStyle = LineStyle.Solid,
                MinorGridlineStyle = LineStyle.Dot
            });

            Model2.Axes.Add(new LinearAxis
            {
                Position = AxisPosition.Left,
                Title = "Значение u",
                Minimum = 0,
                Maximum = 3,
                MajorGridlineStyle = LineStyle.Solid,
                MinorGridlineStyle = LineStyle.Dot
            });

            // Принудительное обновление графиков для отображения изменений
            Model2.InvalidatePlot(true);
        }


        /// Расчет данных для графиков уравнения конвекции
        private void CalculateData()
        {
            // Параметры задачи (фиксированные значения)
            int nx = Convert.ToInt32(NX.Text);                // Количество узлов по пространству 41
            double nt = Convert.ToDouble(NT.Text);            // Число шагов по времени 25
            double dt = Convert.ToDouble(DT.Text);            // Шаг по времени (в секундах) 0.005
            double c = Convert.ToDouble(C.Text);              // Скорость переноса (в м/с или условных единицах)
            double l = Convert.ToDouble(L.Text);              // длина расчетной области
            double dx = l / (nx - 1);                         // Шаг по пространству (равномерная сетка)
            double cfl = c * dt / dx;                         // Число Куранта - критерий устойчивости явных схем
            CFL.Text = Convert.ToString(cfl);
            DX.Text = Convert.ToString(dx);


            // Создание пространственной сетки (массива координат x)
            double[] x = new double[nx];
            for (int i = 0; i < nx; i++)
            {
                x[i] = i * dx;  // Равномерное распределение от 0 до L
            }

            // Инициализация массивов для начальных условий
            double[] uInitial = new double[nx];  // Сохраняем начальное распределение
            double[] u = new double[nx];         // Рабочий массив для расчетов

            // Задание начальных условий:
            // 1. Базовое значение 1.0 на всей области
            for (int i = 0; i < nx; i++)
            {
                uInitial[i] = 1.0;
                u[i] = 1.0;  // Копируем в рабочий массив
            }

            // 2. Прямоугольный импульс высотой 2.0 на отрезке от x=0.5 до x=1.0
            // Определение индексов начала и конца импульса
            int startIndex = (int)(0.5 / dx);
            int endIndex = (int)(1.0 / dx) + 1;

            // Установка значений 2.0 в области импульса
            for (int i = startIndex; i <= Math.Min(endIndex, nx - 1); i++)
            {
                uInitial[i] = 2.0;
                u[i] = 2.0;
            }

            // Вызов метода решения уравнения конвекции
            if (Metod.SelectedItem.ToString() == "Метод Лакса-Вендроффа")
            {
                var result = LaxVend(nx, c, dx, dt, nt, u);
                finalData = result; // Распределение после моделирования 
            }
            else if (Metod.SelectedItem.ToString() == "Схема с разностью вперед")
            {
                var result = Upwind(nx, c, dx, dt, nt, u);
                finalData = result; // Распределение после моделирования 
            }
            else if (Metod.SelectedItem.ToString() == "Схема с центральной разностью")
            {
                var result = Central_(nx, c, dx, dt, nt, u);
                finalData = result; // Распределение после моделирования 
            }
            else if (Metod.SelectedItem.ToString() == "Схема Лакса")
            {
                var result = Lax(nx, c, dx, dt, nt, u);
                finalData = result; // Распределение после моделирования 
            }
            else ConfigureEmptyModels();

            analyticData = CalculateAnalyticSolution(x, c, dt * nt);

            // Сохранение результатов в поля класса
            xData = x;               // Координаты узлов сетки
            initialData = uInitial;  // Начальное распределение

        }


        // Метод Лакса-Вендроффа
        private double[]
            LaxVend(int nx, double c, double dx, double dt, double nt, double[] u)
        {
            //------------------------------------------------------------------------------------------------
            // Основной цикл интегрирования по времени
            // Используется Метод Лакса-Вендроффа
            double coeff = c * dt / dx;
            double coeff2 = coeff * coeff;

            for (int n = 0; n < nt; n++)
            {
                double[] un = new double[nx];
                Array.Copy(u, un, nx);

                // Формула Лакса-Вендроффа:
                // u_i^{n+1} = u_i^n - c·dt/(2dx)·(u_{i+1}^n - u_{i-1}^n)  + (c²·dt²)/(2dx²)·(u_{i+1}^n - 2u_i^n + u_{i-1}^n)
                for (int i = 1; i < nx - 1; i++)
                {
                    u[i] = un[i] - 0.5 * coeff * (un[i + 1] - un[i - 1]) + 0.5 * coeff2 * (un[i + 1] - 2 * un[i] + un[i - 1]);
                }

                // Граничные условия
                u[0] = 1.0;
                u[nx - 1] = u[nx - 2];
            }

            //------------------------------------------------------------------------------------------------


            // Сохранение конечного распределения
            double[] uFinal = new double[nx];
            Array.Copy(u, uFinal, nx);

            // Возврат результатов
            return uFinal;
        }
        // Схема с разностью вперед
        private double[]
            Upwind(int nx, double c, double dx, double dt, double nt, double[] u)
        {

            //------------------------------------------------------------------------------------------------
            // Основной цикл интегрирования по времени
            // Используется Схема с разностью вперед
            for (int n = 0; n < nt; n++)
            {
                double[] un = new double[nx];
                Array.Copy(u, un, nx);

                // Формула схемы с разностью вперед
                for (int i = 1; i < nx; i++)
                {
                    u[i] = un[i] - c * dt / dx * (un[i] - un[i - 1]);
                }

                // Граничное условие слева
                u[0] = 1.0;
            }
            //------------------------------------------------------------------------------------------------


            // Сохранение конечного распределения
            double[] uFinal = new double[nx];
            Array.Copy(u, uFinal, nx);

            // Возврат результатов
            return uFinal;
        }
        // Схема с центральной разностью
        private double[]
            Central_(int nx, double c, double dx, double dt, double nt, double[] u)
        {
            //------------------------------------------------------------------------------------------------
            // Основной цикл интегрирования по времени
            // Используется Схема с центральной разностью
            for (int n = 0; n < nt; n++)
            {
                double[] un = new double[nx];
                Array.Copy(u, un, nx);

                // Формула с центральной разностью
                for (int i = 1; i < nx - 1; i++)
                {
                    u[i] = un[i] - c * dt / (2 * dx) * (un[i + 1] - un[i - 1]);
                }

                //  Другие граничные условия
                u[0] = 1.0;           // Постоянное значение слева
                u[nx - 1] = u[nx - 2]; // Условие Неймана справа
            }
            //------------------------------------------------------------------------------------------------


            // Сохранение конечного распределения
            double[] uFinal = new double[nx];
            Array.Copy(u, uFinal, nx);

            // Возврат результатов
            return uFinal;
        }
        //Схема Лакса
        private double[]
            Lax(int nx, double c, double dx, double dt, double nt, double[] u)
        {



            //------------------------------------------------------------------------------------------------
            // Основной цикл интегрирования по времени
            // Используется Схема Лакса
            for (int n = 0; n < nt; n++)
            {
                double[] un = new double[nx];
                Array.Copy(u, un, nx);

                // Формула схемы Лакса
                for (int i = 1; i < nx - 1; i++)
                {
                    u[i] = 0.5 * (un[i + 1] + un[i - 1]) - c * dt / (2 * dx) * (un[i + 1] - un[i - 1]);
                }

                // Граничные условия (экстраполяция)
                u[0] = u[1];
                u[nx - 1] = u[nx - 2];
            }
            //------------------------------------------------------------------------------------------------


            // Сохранение конечного распределения
            double[] uFinal = new double[nx];
            Array.Copy(u, uFinal, nx);

            // Возврат результатов
            return uFinal;
        }

        /// Расчет аналитического решения уравнения переноса для прямоугольного импульса
        private double[]
            CalculateAnalyticSolution(double[] x, double c, double totalTime)
        {
            double[] analytic = new double[x.Length];
            double shift = c * totalTime; // Смещение импульса за общее время

            for (int i = 0; i < x.Length; i++)
            {
                // Начальное значение везде 1
                analytic[i] = 1.0;

                // Если координата попадает в область смещенного импульса
                if (x[i] >= (0.5 + shift) && x[i] <= (1.0 + shift))
                {
                    analytic[i] = 2.0;
                }
            }

            return analytic;
        }

        // Построение графика
        private void ConfigureModels()
        {
            // Очистка предыдущих данных
            Model2.Series.Clear();
            Model2.Axes.Clear();


            // Настройка осей
            Model2.Axes.Add(new LinearAxis
            {
                Position = AxisPosition.Bottom,
                Title = "Координата x",
                MajorGridlineStyle = LineStyle.Solid,
                MinorGridlineStyle = LineStyle.Dot
            });

            Model2.Axes.Add(new LinearAxis
            {
                Position = AxisPosition.Left,
                Title = "Значение u",
                MajorGridlineStyle = LineStyle.Solid,
                MinorGridlineStyle = LineStyle.Dot
            });

            // Создание серии для начального распределения
            var initialSeries = new LineSeries
            {
                Title = "Начальное распределение",
                Color = OxyColors.Gray,             // Красный цвет
                LineStyle = LineStyle.Dash,        // Пунктирная линия
                //MarkerType = MarkerType.Square,    // Квадратные маркеры
                MarkerSize = 3
            };

            // Создание серии для конечного распределения
            var finalSeries2 = new LineSeries
            {
                Title = "Конечное распределение",
                Color = OxyColors.Red,
                LineStyle = LineStyle.Solid,
                MarkerType = MarkerType.Circle,
                MarkerSize = 3
            };

            // Создание серии для аналитического решения
            var analyticSeries = new LineSeries
            {
                Title = "Аналитическое решение",
                Color = OxyColors.Blue,           // Зеленый цвет
                LineStyle = LineStyle.DashDot,     // Штрихпунктирная линия
                //MarkerType = MarkerType.Triangle,  // Треугольные маркеры
                MarkerSize = 4
            };

            // Заполнение обеих серий данными
            for (int i = 0; i < xData.Length; i++)
            {
                initialSeries.Points.Add(new DataPoint(xData[i], initialData[i]));
                finalSeries2.Points.Add(new DataPoint(xData[i], finalData[i]));
                analyticSeries.Points.Add(new DataPoint(xData[i], analyticData[i]));
            }

            // Добавление серий в модель
            Model2.Series.Add(initialSeries);
            Model2.Series.Add(finalSeries2);
            Model2.Series.Add(analyticSeries);

            // Обновление графикa
            Model2.InvalidatePlot(true);
        }

        // Создание графика
        private void Draw_Click(object sender, RoutedEventArgs e)
        {
            UpdatePlot();
            isDataCalculated = true;
        }

        // Сброс графика
        private void Button_Click(object sender, RoutedEventArgs e)
        {
            // Возврат к пустым графикам (сетка без данных)
            ConfigureEmptyModels();
        }

        // Изменение графиков при изменении значений nx,nt,dt
        private void Param_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (isDataCalculated)
            {
                UpdatePlot();
            }
        }

        //Обновление графика
        private async void UpdatePlot()
        {

            try
            {
                // Расчет данных
                CalculateData();

                // Построение графиков
                ConfigureModels();
            }
            catch (Exception ex)
            {
                // Обработка ошибок (например, некорректный ввод)
                ConfigureEmptyModels();
            }
        }

        // Отображение подсказок
        private void Button_Click_1(object sender, RoutedEventArgs e)
        {
            if (Rect_1.Visibility == Visibility.Visible)
            {
                Rect_1.Visibility = Visibility.Hidden;
                Note1.Visibility = Visibility.Visible;
                Tbl_1.Visibility = Visibility.Hidden;
                Tbl_2.Visibility = Visibility.Hidden;
                Im_1.Visibility = Visibility.Hidden;
            }
            else
            {
                Rect_2.Visibility = Visibility.Hidden;
                Tbl_3.Visibility = Visibility.Hidden;


                Rect_1.Visibility = Visibility.Visible;
                Note1.Visibility = Visibility.Hidden;
                Tbl_1.Visibility = Visibility.Visible;
                Tbl_2.Visibility = Visibility.Visible;
                Im_1.Visibility = Visibility.Visible;
            }

        }

        // Управление подсказками
        private void Metod_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (Metod.SelectedItem.ToString() == "Метод Лакса-Вендроффа")
            {
                //string path = @"C:\Users\Huawei\Desktop\Нелинейные модели\nelmod\nelmod\LaxV.png";
                Tbl_1.Text = "Основная идея:\n\n" +
                    "Метод представляет собой развитие подхода, основанного на разложении в ряд Тейлора по времени. Вместо простой замены производных разностями используется тот факт, что временные производные можно выразить через пространственные с помощью исходного дифференциального уравнения. Это позволяет повысить порядок точности.\n\n" +
                    "Теоретические особенности:\n\n" +
                    "Схема обладает вторым порядком точности как по времени, так и по пространству, что делает её достаточно точной для гладких решений. Однако повышенная точность достигается ценой усложнения вычислительного алгоритма — в формуле присутствуют дополнительные члены по сравнению с простейшими схемами.\n" +
                    "Физически метод можно интерпретировать как комбинацию конвективного переноса и небольшой искусственной диссипации (рассеяния), которая стабилизирует решение, но не размывает его так сильно, как схемы первого порядка.\n\n" +
                    "Область применения:\n\n" +
                    "Идеально подходит для задач, где решение является гладким (не имеет резких скачков) и требуется высокая точность. Широко используется в аэродинамических расчётах, моделировании течений с высокой точностью, задачах прогноза погоды. На резких фронтах может порождать нефизические осцилляции, известные как эффект Гиббса.";
                Tbl_2.Text = "Метод Лакса-Вендроффа\n\nФормула:\n";
                //Im_1.Source = new BitmapImage(new Uri(path));
                Im_1.Source = new BitmapImage(new Uri("pack://application:,,,/LaxV.png"));
                UpdatePlot();
            }
            else if (Metod.SelectedItem.ToString() == "Схема с разностью вперед")
            {
                // string path = @"C:\Users\Huawei\Desktop\Нелинейные модели\nelmod\nelmod\Upwind.png";
                //Im_1.Source = new BitmapImage(new Uri(path));
                Tbl_1.Text = "Физическая основа:\n\n" +
                    "Метод основывается на фундаментальном физическом принципе — информация в конвективном процессе распространяется вдоль характеристик (линий, по которым переносится величина). Если скорость переноса положительна, то влияние на каждую точку приходит слева, и для вычисления будущего значения нужно использовать информацию с той стороны, откуда приходит воздействие.\n\n" +
                    "Ключевые свойства:\n\n" +
                    "Это самая простая и физически обоснованная схема первого порядка точности. Её главное достоинство — монотонность: она никогда не создаёт новых максимумов или минимумов, что особенно важно при расчёте разрывных решений (ударных волн, фронтов горения).\n" +
                    "Однако простота имеет свою цену — схема обладает значительной численной диффузией (размыванием). Это означает, что резкие фронты со временем \"расплываются\", теряя свою чёткость. Физически это можно объяснить тем, что схема фактически решает не исходное уравнение конвекции, а уравнение конвекции-диффузии с искусственным коэффициентом переноса.\n\n" +
                    "Практическое значение:\n\n" +
                    "Широко применяется в инженерных расчётах, где важна устойчивость и надежность, а не максимальная точность. Является основой для построения более сложных TVD-схем (с полной вариацией, не возрастающей со временем).";
                Tbl_2.Text = "Схема с разностью вперед\n\nФормула:\n";
                //Im_1.Source = new BitmapImage(new Uri("pack://application:,,,/Upwind.PNG"));
                //Im_1.Source = new BitmapImage(new Uri("/Upwind.png", UriKind.Relative));
                Im_1.Source = new BitmapImage(new Uri("pack://application:,,,/Upwind.png", UriKind.RelativeOrAbsolute));
                UpdatePlot();
            }
            else if (Metod.SelectedItem.ToString() == "Схема с центральной разностью")
            {
                //string path = @"C:\Users\Huawei\Desktop\Нелинейные модели\nelmod\nelmod\Central.png";
                //Im_1.Source = new BitmapImage(new Uri(path));
                Im_1.Source = new BitmapImage(new Uri("pack://application:,,,/Central.png", UriKind.RelativeOrAbsolute));
                Tbl_1.Text = "Математическая концепция:\n\n" +
                    "Использует симметричную аппроксимацию пространственной производной — значение в точке вычисляется через соседние точки с обеих сторон. Это наиболее естественный с математической точки зрения подход, поскольку центральная разность имеет более высокий порядок точности, чем односторонние разности.\n\n" +
                    "Фундаментальная проблема:\n\n" +
                    "Несмотря на математическую элегантность, схема обладает катастрофическим недостатком — она абсолютно неустойчива для уравнения конвекции. Это означает, что любые малые погрешности (ошибки округления, неточности начальных данных) будут экспоненциально расти со временем, делая решение бессмысленным.\n" +
                    "Теоретический анализ показывает, что такая схема не учитывает направление переноса информации, что приводит к нарушениям причинно-следственных связей в численной модели. Решение \"узнаёт\" о том, что происходит впереди по потоку, что физически некорректно.\n\n" +
                    "Учебное значение:\n\n" +
                    "Несмотря на практическую непригодность, схема важна для понимания основ теории устойчивости разностных схем. Она наглядно демонстрирует, что формально более точная аппроксимация не всегда приводит к лучшему численному методу, и что физические соображения часто важнее математических.";
                Tbl_2.Text = "Схема с центральной разностью\n\nФормула:\n";
                UpdatePlot();
            }
            else if (Metod.SelectedItem.ToString() == "Схема Лакса")
            {
                //string path = @"C:\Users\Huawei\Desktop\Нелинейные модели\nelmod\nelmod\Lax.png";
                //Im_1.Source = new BitmapImage(new Uri(path));
                Im_1.Source = new BitmapImage(new Uri("pack://application:,,,/Lax.png", UriKind.RelativeOrAbsolute));
                Tbl_1.Text = "Компромиссный подход:\n\n" +
                    "Метод был разработан как попытка стабилизировать неустойчивую центральную разность путём введения искусственной диссипации. Основная идея — заменить значение в текущей точке на среднее арифметическое значений в соседних точках.\n\n" +
                    "Механизм стабилизации:\n\n" +
                    "Добавление операции усреднения эквивалентно введению в уравнение дополнительного члена, описывающего диффузию (вязкость). Этот искусственный коэффициент диссипации подавляет растущие осцилляции и делает схему устойчивой, но одновременно приводит к сильному размыванию решения.\n" +
                    "Можно сказать, что схема Лакса \"жертвует\" точностью ради устойчивости. Она представляет собой пример того, как можно \"исправить\" неустойчивую схему, хотя и ценой ухудшения других характеристик.\n\n" +
                    "Историческое и методическое значение:\n\n" +
                    "Схема сыграла важную роль в истории вычислительной гидродинамики как один из первых устойчивых методов. Она до сих пор используется в учебных целях для демонстрации базовых принципов построения разностных схем, а также в некоторых практических задачах, где большая численная вязкость не является критическим недостатком.";
                Tbl_2.Text = "Схема Лакса\n\nФормула:\n";
                UpdatePlot();
            }
        }
        // легенда графика
        private void Legendary_Click(object sender, RoutedEventArgs e)
        {
            if (Model2.Legends.Any())
            {
                var legend = Model2.Legends[0];
                legend.IsLegendVisible = !legend.IsLegendVisible;
                Model2.InvalidatePlot(true);
            }
        }

        //О программе
        private void Button_Click_2(object sender, RoutedEventArgs e)
        {
            Tbl_3.Text = "Программа для исследования нелинейных методов вычислительной аэродинамики\n\n" +
                "Кафедра №8 'Прикладной математики и информатики'\n\n" +
                "Авторы:\n\n" +
                "студенты 320 учебной группы Галкина А.К. и Маковьёва Е.А.,старший преподаватель кафедры №8 Прирез А.В., доцент кафедры №8 Земсков Ю.В.\n\n" +
                "О программе:\n\n" +
                "Программа предназначена для численного решения одномерного линейного уравнения конвекции с использованием явных конечно-разностных схем. Для работы необходимо задать параметры моделирования: количество узлов по пространству, шагов по времени, шаг по времени, скорость переноса и длину расчётной области. Пользователь может выбрать одну из четырёх численных схем: метод Лакса-Вендроффа, схема с разностью вперёд, схема с центральной разностью и схема Лакса. Программа выполняет моделирование, вычисляет аналитическое решение для сравнения, визуализирует результаты на графиках и рассчитывает число Куранта для контроля устойчивости. Тип ЭВМ: IBM PC-совместимый ПК, ОС: Windows 7 и выше.\n\n" +
                "Язык программирования: С#\n\n";
            if (Rect_2.Visibility == Visibility.Visible)
            {

                Rect_1.Visibility = Visibility.Hidden;
                Rect_2.Visibility = Visibility.Hidden;
                Tbl_3.Visibility = Visibility.Hidden;
                Note1.Visibility = Visibility.Visible;
            }
            else
            {
                Rect_1.Visibility = Visibility.Hidden;
                Tbl_1.Visibility = Visibility.Hidden;
                Tbl_2.Visibility = Visibility.Hidden;
                Im_1.Visibility = Visibility.Hidden;
                Rect_2.Visibility = Visibility.Visible;
                Tbl_3.Visibility = Visibility.Visible;
                Note1.Visibility = Visibility.Hidden;
            }
        }
    }
}