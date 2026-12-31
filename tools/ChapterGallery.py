"""Build the offline Chapter II gallery from a successful -dsVerify run."""
import argparse
import base64
import json
from pathlib import Path
import struct
import subprocess
from tempfile import TemporaryDirectory

ROOT = Path(__file__).resolve().parents[1]
TOOLS = ROOT / "tools"
AREA = ROOT / "Unity/Assets/Deathsend"
# The eight chapter flights follow Region order. Solar Wake returns to OriginMind. The last item of a row marks a spoiler.
CHAPTERS = [
    ("Обратный рейс", "NEXUS", "#69e4f0", [
        ("return-rotor", "Второй борт", "На запрос о стыковке станция отвечает, что корабль с вашим кодом уже внутри. Лиловая метка уходит в коллектор.", "M", "Открыть карту"),
        ("return-doors", "Ритм шлюза", "За очередным поворотом проём попеременно открывается и закрывается. Остановитесь перед барьером и дождитесь голубого просвета.", "X", "Затормозить"),
        ("return-fleet", "Камера 427", "Под потолком заброшенного ангара висят два ряда кораблей. Их опознавательные коды совпадают с вашим.", "24", "Совпадения", True),
    ]),
    ("Второй голос", "GENESIS", "#8ce9c5", [
        ("voice-drive", "Два ключа", "Левую шахту займёт напарник. Доберитесь до правого привода и дождитесь сигнала о том, что оба ключа на месте.", "6", "Занять привод"),
        ("voice-cover", "На страже", "Прикажите напарнику остаться у считывателя. Пока идёт копирование, перехватывайте атакующие машины у входа в зал.", "5", "Охранять узел"),
    ]),
    ("Пекло", "FURNACE", "#ffb06d", [
        ("forge-hot", "Горячая жила", "Внизу течёт расплав. Когда корпус нагрет на 60 процентов, лазер остывает вдвое медленнее. Для длинной очереди сначала выйдите из жара.", "Tab", "Сменить маршрут"),
        ("forge-cold", "Верхняя шахта", "Кольца охлаждения помогут добраться до теплоотвода. У насоса можно снять накопившийся жар и восстановить повреждённую систему.", "F", "Подключиться"),
        ("forge-wall", "Заслон", "Литейщик перекрывает ход огнём. Если в это время за корпус уцепился Клещ, сбросьте его резким креном.", "Q / E", "Крен"),
    ]),
    ("Сердце кузницы", "АРХИТЕКТОР", "#ff9672", [
        ("maker-approach", "Венец", "Древняя машина занимает почти всю ширину зала. Пройдите между манипуляторами, чтобы добраться до внешних генераторов.", "85 м", "Дальность атаки генератора"),
        ("maker-drive", "Боковые шлюзы", "После падения щита машина меняет форму. Выбейте два привода, пока охрана не оттеснила вас к краю арены.", "2", "Привода"),
        ("maker-heart", "Внутри машины", "Центральный ход ведёт к матрице. Запомните ориентиры. После её уничтожения кораблю придётся вернуться через ту же конструкцию.", "48 с", "Время на выход", True),
    ]),
    ("Зеркало", "СЕКТОР 07", "#a7c1ff", [
        ("mirror-ruins", "Два ангара", "Уцелевший док в одном слое оказывается руинами в другом. Ищите белые точки на карте. Они есть в обеих версиях станции.", "Tab", "Переключить слой"),
        ("field-log", "Память места", "Удерживайте L на обломке или машине в пределах 96 метров. В ангаре журнал покажет найденные записи и подскажет, где искать остальные.", "F5", "Бортовой журнал"),
    ]),
    ("Раскол", "FRACTURE", "#cca5ff", [
        ("split-window", "Окно в прошлое", "За стеклом пролетит ваш собственный корабль. Манёвр повторяется с задержкой. В соседней камере это поможет открыть проход.", "4 с", "Задержка эха"),
        ("split-record", "В паре с собой", "Остановитесь на лиловом замке до сигнала, затем летите к золотому. Эхо должно занять первое кольцо, пока вы удерживаете второе.", "X", "Удержать позицию"),
    ]),
    ("Первородный", "ОРБИТА A-17", "#77dcff", [
        ("orbit-sky", "По ту сторону шлюза", "Впервые можно выйти из тесных тоннелей и облететь астероид. У него два входа. Из открытого космоса видны обломки и орбитальная станция.", "Tab", "Выбрать шахту на обратном пути"),
        ("orbit-array", "Станция связи", "На орбите приходят сигналы бедствия. Можно отклониться от маршрута и помочь буксиру, закрыть утечку или отбить налёт.", "F6", "Переключить вызов"),
    ]),
    ("Воссоединение", "ДВА КОВЧЕГА", "#b1ecaf", [
        ("ending-ark", "Общая память", "Восстановите связь с обоими ковчегами. У каждого сначала придётся отразить атаку. Затем подойдите к приёмнику.", "F", "Поднять память"),
        ("ending-line", "Три линии", "Кому доверить сеть? Перелетите к одной из трёх линий. Окончательное решение принимается у центрального ядра.", "Tab", "Выбрать линию", True),
        ("ending-vision", "Наследие", "В этом прохождении пилот передал сеть следующему поколению Genesis. При повторном вылете можно посмотреть две другие развязки.", "3", "Варианта финала", True),
        ("epilogue-haven", "После выбора", "Колыбель Genesis открылась на новом маршруте. В свободном полёте сюда можно вернуться за ракетами и энергией.", "L", "Выбрать мир в ангаре", True),
    ]),
    ("Солнечный след", "ОРБИТА A-17", "#70e9dc", [
        ("wind-drift", "Под защитой A-17", "Выходите из шахты в голубую полосу. Магнитное поле скалы отклоняет солнечный ветер. В тени астероида можно подойти к спутнику.", "F7", "Выбрать вылет в ангаре"),
        ("wind-plan", "Поворот в космосе", "Кольца на карте показывают сечения потока. Полоса изгибается, поэтому на прямом пути к «Гелиосу» корабль попадёт под облучение.", "M", "Карта и пауза"),
        ("wind-edge", "Потеря защиты", "У кромки дымка теплеет. За ней маршрут переключится на обратный путь. Сразу летите к голубой метке, чтобы не потерять щит и броню.", "1,5 с", "До первого урона"),
        ("wind-defence", "Под прицелом", "На спутнике три лазерные батареи. Уходите с красной линии в сторону. Захватите цель и откройте огонь.", "155 м", "Дальность поражения"),
        ("wind-port", "Шлюз «Гелиоса»", "Когда погаснет последняя батарея, летите к голубому кольцу в центре спутника. За ним начинается коридор к реликварию.", "X", "Затормозить у входа"),
        ("wind-stone", "Солнечный камень", "Извлечение запустит самоуничтожение. Пока камень в гнезде, можно спокойно развернуть корабль к шлюзу.", "F", "Забрать камень"),
        ("wind-return", "Обратный курс", "Пройдите по изгибу потока к зелёным кольцам. Укрытие находится внутри камня, поэтому важно успеть влететь в шахту.", "31 с", "До взрыва", True),
        ("wind-blast", "Последний свет «Гелиоса»", "Камень на борту. Пока волна расходится по орбите, порода A-17 защищает корабль.", "F7", "Повторить вылет", True),
    ]),
]


def encode(path):
    return base64.b64encode(path.read_bytes()).decode("ascii")


def ambience(folder):
    """Run the same deterministic RenderAir loop as Unity, writing PCM instead of an AudioClip."""
    spatial = (AREA / "SpatialMix.cs").read_text("utf-8")
    loop = spatial[spatial.index("const int rate=", spatial.index("static AudioClip RenderAir")):
                   spatial.index("var clip=AudioClip.Create")]
    worlds = (AREA / "Core/Worlds.cs").read_text("utf-8")
    themes = worlds.split("enum Region")[1].split("{")[1].split("}")[0].replace(" ", "").split(",")
    assert themes[9:] == "Service Chorus Furnace Architect Reflection Fracture OriginMind Reunion".split()
    code = """using System;
using System.IO;
using System.Text;
const int InteriorCount=17;
for(int theme=9;theme<InteriorCount;theme++){
""" + loop + """
using var w = new BinaryWriter(File.Create($"{theme}.wav"));
void Four(string s)=>w.Write(Encoding.ASCII.GetBytes(s));
Four("RIFF"); w.Write(36+len*2); Four("WAVE"); Four("fmt "); w.Write(16);
w.Write((short)1); w.Write((short)1); w.Write(rate); w.Write(2*rate);
w.Write((short)2); w.Write((short)16); Four("data"); w.Write(len*2);
foreach(var s in samples)w.Write((short)MathF.Round(Math.Clamp(s,-1,1)*32767));
}
static class Mathf {
    public static float Clamp(float a,float lo,float hi)=>Math.Clamp(a,lo,hi);
    public static float Lerp(float a,float b,float t)=>a+(b-a)*Math.Clamp(t,0,1);
}
"""
    (folder / "Air.cs").write_text(code, encoding="utf-8")
    (folder / "Air.csproj").write_text(
        '<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net10.0</TargetFramework>'
        '<OutputType>Exe</OutputType><NuGetAudit>false</NuGetAudit></PropertyGroup></Project>', encoding="utf-8")
    subprocess.run(["dotnet", "run", "-c", "Release", "--project", "Air.csproj"], cwd=folder, check=True)
    return [encode(folder / f"{i}.wav") for i in range(9, 17)]


def build(shots, output):
    if output.exists():
        raise FileExistsError(output)
    # The earlier 0.24 capture set remains usable on its own.
    wake = (shots / "wind-drift.png").exists()
    chapters = CHAPTERS if wake else CHAPTERS[:-1]
    photos = {}
    for _, _, _, frames in chapters:
        for key, *_ in frames:
            file = shots / (key + ".png")
            with file.open("rb") as f:
                header = f.read(24)
            if header[:8] != b"\x89PNG\r\n\x1a\n" or struct.unpack(">II", header[16:24]) != (1280, 720):
                raise ValueError(f"Expected an original 1280x720 capture in {file}")
            photos[key] = encode(file)
    with TemporaryDirectory(dir=output.parent) as tmp:
        sounds = ambience(Path(tmp))
    template = (TOOLS / "ChapterGallery.html").read_text("utf-8")
    if wake:
        sounds.append(sounds[6])
    payload = json.dumps([chapters, photos, sounds], ensure_ascii=False, separators=(",", ":")).replace("</", r"<\/")
    if template.count("__MEDIA__") != 1:
        raise ValueError("Expected one gallery data slot")
    with output.open("x", encoding="utf-8") as f:
        f.write(template.replace("__MEDIA__", payload).replace("__VERSION__", "0.25.0" if wake else "0.24.0"))
    print(f"{len(photos)} captures and {len(sounds)} ambience loops in {output}")


if __name__ == "__main__":
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("captures", type=Path)
    cli.add_argument("output", type=Path)
    args = cli.parse_args()
    build(args.captures.resolve(), args.output.resolve())
