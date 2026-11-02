using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using FixedData;
using FixedData.Json;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace FixedData.Tests
{
    public sealed class JsonDataManagerTests
    {
        private JsonDataManager _manager;

        [SetUp]
        public void SetUp()
        {
            _manager = new JsonDataManager();
            TrackingRow.OnLoadCount = 0;
        }

        [Test]
        public void Load_ReturnsTrue_WhenRowsLoadSuccessfully()
        {
            _manager.Register<int, IntRow>("Items");
            var source = new MemoryJsonSheetSource(new Dictionary<string, string>
            {
                { "Items.json", "[{\"Id\":1},{\"Id\":2}]" },
            });

            Assert.That(_manager.Load(source), Is.True);
            Assert.That(_manager.Count<int, IntRow>(), Is.EqualTo(2));
            Assert.That(_manager.TryGet(1, out IntRow row), Is.True);
            Assert.That(row.Id, Is.EqualTo(1));
        }

        [Test]
        public void Load_ReturnsTrue_ForEmptyJsonArray()
        {
            _manager.Register<int, IntRow>("Empty");
            var source = new MemoryJsonSheetSource(new Dictionary<string, string>
            {
                { "Empty.json", "[]" },
            });

            Assert.That(_manager.Load(source), Is.True);
            Assert.That(_manager.Count<int, IntRow>(), Is.EqualTo(0));
        }

        [Test]
        public void Load_ReturnsFalse_WhenSourceIsNull()
        {
            LogAssert.Expect(LogType.Error, new Regex(@"\[JsonDataManager\] IJsonSheetSource 가 없습니다\."));
            Assert.That(_manager.Load(null), Is.False);
        }

        [Test]
        public void Load_ReturnsFalse_WhenSheetMissing()
        {
            _manager.Register<int, IntRow>("Missing");
            var source = new MemoryJsonSheetSource(new Dictionary<string, string>());

            LogAssert.Expect(LogType.Error, new Regex(@"\[JsonDataManager\] 시트를 찾지 못했습니다\. Missing\.json"));
            Assert.That(_manager.Load(source), Is.False);
        }

        [Test]
        public void Load_ReturnsFalse_OnDuplicateKey()
        {
            _manager.Register<int, IntRow>("Dup");
            var source = new MemoryJsonSheetSource(new Dictionary<string, string>
            {
                { "Dup.json", "[{\"Id\":1},{\"Id\":1}]" },
            });

            LogAssert.Expect(LogType.Error, new Regex(@"1, 같은 키를 가진 데이터가 이미 존재합니다\. 시트: Dup\.json"));
            Assert.That(_manager.Load(source), Is.False);
            Assert.That(_manager.Count<int, IntRow>(), Is.EqualTo(1));
        }

        [Test]
        public void Load_ReturnsFalse_OnNullKey()
        {
            _manager.Register<string, StringKeyRow>("NullKey");
            var source = new MemoryJsonSheetSource(new Dictionary<string, string>
            {
                { "NullKey.json", "[{\"Key\":null}]" },
            });

            LogAssert.Expect(LogType.Error, new Regex(@"\[JsonDataManager\] 키가 없습니다\. 시트: NullKey\.json"));
            Assert.That(_manager.Load(source), Is.False);
            Assert.That(_manager.Count<string, StringKeyRow>(), Is.EqualTo(0));
        }

        [Test]
        public void Register_LogsError_WhenSheetNameRegisteredTwice()
        {
            _manager.Register<int, IntRow>("Sheet");
            LogAssert.Expect(LogType.Error, new Regex(@"\[JsonDataManager\] 시트\(Sheet\.json\)가 이미 등록되어 있습니다\."));
            _manager.Register<int, OtherIntRow>("Sheet");
        }

        [Test]
        public void Register_LogsConflict_WhenStoreModeDiffers_ThenAllowsSameSheetNameAgain()
        {
            _manager.Register<int, IntRow>("Mode");
            LogAssert.Expect(LogType.Error, new Regex(@"\[JsonDataManager\] IntRow 은 단일 행으로 등록되어 있습니다\. 시트: ModeAlt"));
            _manager.RegisterMulti<int, IntRow>("ModeAlt");

            _manager.Register<int, OtherIntRow>("ModeAlt");
            var source = new MemoryJsonSheetSource(new Dictionary<string, string>
            {
                { "Mode.json", "[{\"Id\":1}]" },
                { "ModeAlt.json", "[{\"Id\":5}]" },
            });
            Assert.That(_manager.Load(source), Is.True);
            Assert.That(_manager.TryGet(5, out OtherIntRow row), Is.True);
            Assert.That(_manager.TryGet<int, IntRow>(1, out _), Is.True);
        }

        [Test]
        public void SecondLoad_ReplacesPreviousRows()
        {
            _manager.Register<int, IntRow>("Items");
            var first = new MemoryJsonSheetSource(new Dictionary<string, string>
            {
                { "Items.json", "[{\"Id\":1}]" },
            });
            var second = new MemoryJsonSheetSource(new Dictionary<string, string>
            {
                { "Items.json", "[{\"Id\":2}]" },
            });

            Assert.That(_manager.Load(first), Is.True);
            Assert.That(_manager.TryGet<int, IntRow>(1, out _), Is.True);
            Assert.That(_manager.Load(second), Is.True);
            Assert.That(_manager.TryGet<int, IntRow>(1, out _), Is.False);
            Assert.That(_manager.TryGet(2, out IntRow row), Is.True);
        }

        [Test]
        public void Load_ContinuesAfterRowParseDataThrows()
        {
            _manager.Register<int, ThrowingRow>("Throw");
            var source = new MemoryJsonSheetSource(new Dictionary<string, string>
            {
                { "Throw.json", "[{\"Id\":1,\"ThrowOnParse\":true},{\"Id\":2}]" },
            });

            LogAssert.Expect(LogType.Error, new Regex(@"ThrowingRow, 행 처리 중 에러"));
            Assert.That(_manager.Load(source), Is.False);
            Assert.That(_manager.Count<int, ThrowingRow>(), Is.EqualTo(1));
            Assert.That(_manager.TryGet(2, out ThrowingRow row), Is.True);
        }

        [Test]
        public void RegisterMulti_AllowsSameKeyMultipleRows()
        {
            _manager.RegisterMulti<int, IntRow>("Multi");
            var source = new MemoryJsonSheetSource(new Dictionary<string, string>
            {
                { "Multi.json", "[{\"Id\":1},{\"Id\":1},{\"Id\":2}]" },
            });

            Assert.That(_manager.Load(source), Is.True);
            Assert.That(_manager.TryGetAll(1, out IntRow[] rows), Is.True);
            Assert.That(rows, Has.Length.EqualTo(2));
        }

        [Test]
        public void Load_DeserializesPrivateSetter()
        {
            _manager.Register<int, PrivateSetterRow>("Private");
            var source = new MemoryJsonSheetSource(new Dictionary<string, string>
            {
                { "Private.json", "[{\"Id\":7,\"Label\":\"ok\"}]" },
            });

            Assert.That(_manager.Load(source), Is.True);
            Assert.That(_manager.TryGet(7, out PrivateSetterRow row), Is.True);
            Assert.That(row.Label, Is.EqualTo("ok"));
        }

        [Test]
        public void Load_CallsOnLoadData()
        {
            _manager.Register<int, TrackingRow>("Track");
            var source = new MemoryJsonSheetSource(new Dictionary<string, string>
            {
                { "Track.json", "[{\"Id\":1},{\"Id\":2}]" },
            });

            Assert.That(_manager.Load(source), Is.True);
            Assert.That(TrackingRow.OnLoadCount, Is.EqualTo(2));
        }

        [Test]
        public void TryGetAll_LogsMismatch_WhenStoreIsUnique()
        {
            _manager.Register<int, IntRow>("Only");
            _manager.Load(new MemoryJsonSheetSource(new Dictionary<string, string> { { "Only.json", "[{\"Id\":1}]" } }));

            LogAssert.Expect(LogType.Error, new Regex(@"\[JsonDataManager\] IntRow 은 단일 행 시트입니다\. TryGet 을 사용합니다\."));
            Assert.That(_manager.TryGetAll(1, out IntRow[] _), Is.False);
        }

        private sealed class MemoryJsonSheetSource : IJsonSheetSource
        {
            private readonly Dictionary<string, string> _sheets;

            public MemoryJsonSheetSource(Dictionary<string, string> sheets)
            {
                _sheets = sheets;
            }

            public bool TryGetJson(string sheetFileName, out string jsonText)
            {
                return _sheets.TryGetValue(sheetFileName, out jsonText);
            }
        }

        private sealed class IntRow : IData<int>
        {
            public int Id { get; set; }

            public int GetKey() => Id;

            public void ParseData()
            {
            }

            public void OnLoadData()
            {
            }
        }

        private sealed class OtherIntRow : IData<int>
        {
            public int Id { get; set; }

            public int GetKey() => Id;

            public void ParseData()
            {
            }

            public void OnLoadData()
            {
            }
        }

        private sealed class StringKeyRow : IData<string>
        {
            public string Key { get; set; }

            public string GetKey() => Key;

            public void ParseData()
            {
            }

            public void OnLoadData()
            {
            }
        }

        private sealed class ThrowingRow : IData<int>
        {
            public int Id { get; set; }

            public bool ThrowOnParse { get; set; }

            public int GetKey() => Id;

            public void ParseData()
            {
                if (ThrowOnParse)
                {
                    throw new InvalidOperationException("parse fail");
                }
            }

            public void OnLoadData()
            {
            }
        }

        private sealed class PrivateSetterRow : IData<int>
        {
            public int Id { get; private set; }

            public string Label { get; private set; }

            public int GetKey() => Id;

            public void ParseData()
            {
            }

            public void OnLoadData()
            {
            }
        }

        private sealed class TrackingRow : IData<int>
        {
            public static int OnLoadCount;

            public int Id { get; set; }

            public int GetKey() => Id;

            public void ParseData()
            {
            }

            public void OnLoadData()
            {
                OnLoadCount++;
            }
        }
    }
}
