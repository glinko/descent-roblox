namespace Deathsend
{
    public static class Devices
    {
        public static readonly string[] Bodies={"Зонд Genesis","Вега","Скат","Лазурь"};
        public static string Origin(int cargo)=>cargo==1?"07":cargo==2?"NEXUS":"A-17";
        public static readonly string[] Memory={
            "«Из дока ушли двое. Вернулся один.»",
            "«Мы сохранили голос второго в ядре.»",
            "«Теперь он летит рядом с тобой.»"
        };
        static readonly string[] names={"Свободно","Эхолокатор","Маскировка","Энергетический щит","Телепорт","Ремонтные дроны","Гравитационная ловушка"};
        static readonly int[] delay={0,12,22,24,13,35,21};
        public static int Delay(Tool t)=>delay[(int)t];
        public static string Name(Tool t)=>names[(int)t];
        public static readonly string[] Info={
            "Метки врагов и тайников в радиусе 160 м.",
            "Скрывает на 6 с. Выстрел выдаёт позицию.",
            "Поглощает 60 урона в течение 10 с.",
            "Рывок на 28 м до первого препятствия.",
            "Восстанавливают до 30 единиц брони.",
            "Замедляет цели и снаряды в сфере 22 м."
        };
        public static readonly string[] Grade={
            "II   /   260 м   •   Сектор 07","II   /   10 с   •   Сектор 07",
            "II   /   95 урона   •   NEXUS","II   /   42 м   •   NEXUS",
            "II   /   50 брони   •   A-17","II   /   радиус 33 м   •   A-17"
        };
    }
}
