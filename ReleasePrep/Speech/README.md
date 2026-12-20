# Озвучка BEYOUND THE ABYSS

Игра воспроизводит подготовленные англоязычные WAV из Assets/Everywhere/Resources/CampaignVoices. Интернет и микрофон для воспроизведения не нужны. Язык субтитров управляется настройками кампании. Старые реплики используются, если нужной записи нет.

## Источники и инструменты

- [Unity-Sherpa-ONNX](https://github.com/Ponyu-dev/Unity-Sherpa-ONNX/tree/ebfccf15158d430f8ec15a17344f48ce632adc75) — исходники TtsEngine и TtsConfigBuilder на этапе генерации. Для автономного запуска Program.cs предоставляет локальные пути, вывод сообщений и управление временем жизни экземпляра.
- [Kokoro English v0.19](https://github.com/k2-fsa/sherpa-onnx/releases/download/tts-models/kokoro-en-v0_19.tar.bz2) — модель и 11 голосов. [Таблица голосов](https://k2-fsa.github.io/sherpa/onnx/tts/pretrained_models/kokoro.html).
- NuGet [org.k2fsa.sherpa.onnx](https://www.nuget.org/packages/org.k2fsa.sherpa.onnx/1.13.0) и [Windows x64](https://www.nuget.org/packages/org.k2fsa.sherpa.onnx.runtime.win-x64/1.13.0), версия 1.13.0.
- Free Voice Effector из проекта — группы Telephone и Monster. Их ссылки хранятся в CampaignArt.asset.

## Как обновить реплики

1. В lines.txt укажите имя клипа, номер голоса, скорость и текст через вертикальную черту. Если меняется смысл, обновите субтитры и CampaignLexicon.txt.
2. Для повторной генерации после очистки Library восстановите каталог Library/VoiceSource из указанной версии репозитория и распакуйте Kokoro в Library/kokoro-en-v0_19. Из пакетов NuGet положите в Library библиотеку sherpa-onnx.dll из netstandard2.0, onnxruntime.dll и sherpa-onnx-c-api.dll из win-x64/native.
3. Из корня Unity-проекта запустите `dotnet run --project ReleasePrep/Speech/Speech.csproj` с .NET SDK 9. Путь к библиотекам редактора 6000.1.11f1 задан в UnityManaged. Записи появятся в Library/CampaignVoices.
4. Прослушайте изменённые реплики, замените нужные WAV в Assets/Everywhere/Resources/CampaignVoices и сохраните их .meta. Для мимики оставьте Decompress On Load. Проверьте звонки после паузы и убедитесь, что финальная фраза заканчивается до загрузки следующей сцены.

## Мимика и проверка

Отдельный CrewFace создан из модели Scientist Male 2. FaceScan.cs.txt содержит инструмент генерации для изолированной копии редактора с импортом исходной модели в режиме Read/Write. Он рассчитан на конкретные индексы вершин этой модели. Исходная модель в основном проекте не меняется.

SpeakingFace связывает силу и характер звука с раскрытием рта и округлением губ. Эмоция зависит от реплики. Это процедурная анимация без покадровой фонемной разметки. У прохожих общий базовый меш, в том числе у персонажей с женским голосом.
