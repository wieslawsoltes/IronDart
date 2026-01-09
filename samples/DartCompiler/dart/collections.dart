// collections.dart - List, Map, Set operations

void listDemo() {
  print('=== List Demo ===');
  
  // List literals and operations
  var numbers = [1, 2, 3, 4, 5];
  print('Original: $numbers');
  
  // Add and remove
  numbers.add(6);
  print('After add(6): $numbers');
  
  numbers.remove(3);
  print('After remove(3): $numbers');
  
  // Functional operations
  var doubled = numbers.map((n) => n * 2).toList();
  print('Doubled: $doubled');
  
  var evens = numbers.where((n) => n % 2 == 0).toList();
  print('Evens: $evens');
  
  var sum = numbers.reduce((a, b) => a + b);
  print('Sum: $sum');
  
  var product = numbers.fold(1, (a, b) => a * b);
  print('Product: $product');
  
  // Sorting
  var unsorted = [5, 2, 8, 1, 9];
  unsorted.sort();
  print('Sorted: $unsorted');
  
  // Spread operator
  var combined = [...numbers, ...doubled];
  print('Combined: $combined');
  
  // Collection if/for
  var withConditional = [
    1,
    2,
    if (numbers.length > 3) 3,
    for (var i in [4, 5]) i,
  ];
  print('With conditional: $withConditional');
}

void mapDemo() {
  print('\n=== Map Demo ===');
  
  // Map literals
  var person = {
    'name': 'John',
    'age': 30,
    'city': 'New York',
  };
  print('Person: $person');
  
  // Access and modify
  print('Name: ${person['name']}');
  person['email'] = 'john@example.com';
  print('After adding email: $person');
  
  // Keys and values
  print('Keys: ${person.keys.toList()}');
  print('Values: ${person.values.toList()}');
  
  // Iteration
  print('Entries:');
  person.forEach((key, value) {
    print('  $key: $value');
  });
  
  // Map operations
  var scores = {'Alice': 95, 'Bob': 87, 'Charlie': 92};
  
  var highScores = Map.fromEntries(
    scores.entries.where((e) => e.value >= 90),
  );
  print('High scores (>=90): $highScores');
  
  var transformed = scores.map((key, value) => MapEntry(key.toLowerCase(), value + 5));
  print('Transformed: $transformed');
  
  // Nested maps
  var data = {
    'users': [
      {'name': 'Alice', 'role': 'admin'},
      {'name': 'Bob', 'role': 'user'},
    ],
    'settings': {
      'theme': 'dark',
      'language': 'en',
    },
  };
  print('Nested data: $data');
}

void setDemo() {
  print('\n=== Set Demo ===');
  
  // Set literals
  var fruits = {'apple', 'banana', 'orange'};
  print('Fruits: $fruits');
  
  // Add and remove
  fruits.add('grape');
  print('After add: $fruits');
  
  fruits.add('apple'); // Duplicate, won't be added
  print('After adding duplicate: $fruits');
  
  // Set operations
  var set1 = {1, 2, 3, 4, 5};
  var set2 = {4, 5, 6, 7, 8};
  
  print('Set1: $set1');
  print('Set2: $set2');
  print('Union: ${set1.union(set2)}');
  print('Intersection: ${set1.intersection(set2)}');
  print('Difference (1-2): ${set1.difference(set2)}');
  
  // Contains
  print('Set1 contains 3: ${set1.contains(3)}');
  print('Set1 contains 10: ${set1.contains(10)}');
  
  // Convert from list (removes duplicates)
  var listWithDupes = [1, 2, 2, 3, 3, 3, 4, 4, 4, 4];
  var setFromList = listWithDupes.toSet();
  print('From list with dupes: $setFromList');
}

void iterableDemo() {
  print('\n=== Iterable Demo ===');
  
  var numbers = [1, 2, 3, 4, 5, 6, 7, 8, 9, 10];
  
  // Lazy operations (not evaluated until needed)
  var pipeline = numbers
      .where((n) => n % 2 == 0)
      .map((n) => n * n)
      .take(3);
  
  print('Pipeline result: ${pipeline.toList()}');
  
  // First, last, single
  print('First even: ${numbers.firstWhere((n) => n % 2 == 0)}');
  print('Last even: ${numbers.lastWhere((n) => n % 2 == 0)}');
  
  // Any, every
  print('Any > 5: ${numbers.any((n) => n > 5)}');
  print('Every > 0: ${numbers.every((n) => n > 0)}');
  
  // Skip and take
  print('Skip 3: ${numbers.skip(3).toList()}');
  print('Take 3: ${numbers.take(3).toList()}');
  print('Skip 2 Take 3: ${numbers.skip(2).take(3).toList()}');
  
  // Expand
  var nested = [[1, 2], [3, 4], [5, 6]];
  var flattened = nested.expand((list) => list).toList();
  print('Flattened: $flattened');
}

void main() {
  listDemo();
  mapDemo();
  setDemo();
  iterableDemo();
  
  print('\nAll collection demos completed!');
}
