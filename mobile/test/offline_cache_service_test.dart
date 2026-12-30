import 'package:flutter_test/flutter_test.dart';
import 'package:shared_preferences/shared_preferences.dart';

import 'package:cyberlab_ai_mobile/core/storage/offline_cache_service.dart';

void main() {
  test('OfflineCacheService writes, reads, and clears JSON maps and lists', () async {
    SharedPreferences.setMockInitialValues({});
    final cache = OfflineCacheService();

    await cache.writeJson('dashboard_summary', {'displayName': 'Meera', 'xp': 120});
    final readMap = await cache.readJsonMap('dashboard_summary');
    expect(readMap, isNotNull);
    expect(readMap!['displayName'], equals('Meera'));
    expect(readMap['xp'], equals(120));

    await cache.writeJson('courses', [
      {'id': 'c1', 'title': 'Network Security'}
    ]);
    final readList = await cache.readJsonList('courses');
    expect(readList, isNotNull);
    expect(readList!.length, equals(1));

    await cache.clearAll();
    expect(await cache.readJsonMap('dashboard_summary'), isNull);
    expect(await cache.readJsonList('courses'), isNull);
  });
}
