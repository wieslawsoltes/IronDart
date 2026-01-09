// async_demo.dart - Async/await and Future examples

import 'dart:async';

// Simulates fetching user data
Future<Map<String, dynamic>> fetchUser(int id) async {
  print('Fetching user $id...');
  await Future.delayed(Duration(milliseconds: 100));
  
  return {
    'id': id,
    'name': 'User $id',
    'email': 'user$id@example.com',
  };
}

// Simulates fetching posts for a user
Future<List<String>> fetchPosts(int userId) async {
  print('Fetching posts for user $userId...');
  await Future.delayed(Duration(milliseconds: 100));
  
  return [
    'Post 1 by User $userId',
    'Post 2 by User $userId',
    'Post 3 by User $userId',
  ];
}

// Demonstrates sequential async operations
Future<void> sequentialDemo() async {
  print('\n=== Sequential Async Demo ===');
  
  var user = await fetchUser(1);
  print('User fetched: $user');
  
  var posts = await fetchPosts(user['id'] as int);
  print('Posts fetched: $posts');
}

// Demonstrates parallel async operations
Future<void> parallelDemo() async {
  print('\n=== Parallel Async Demo ===');
  
  var futures = [
    fetchUser(1),
    fetchUser(2),
    fetchUser(3),
  ];
  
  var users = await Future.wait(futures);
  print('All users fetched:');
  for (var user in users) {
    print('  - $user');
  }
}

// Demonstrates Stream usage
Stream<int> countStream(int max) async* {
  for (var i = 1; i <= max; i++) {
    await Future.delayed(Duration(milliseconds: 50));
    yield i;
  }
}

Future<void> streamDemo() async {
  print('\n=== Stream Demo ===');
  
  print('Counting to 5:');
  await for (var count in countStream(5)) {
    print('  Count: $count');
  }
  
  // Using stream methods
  print('\nStream with transformations:');
  var sum = await countStream(5)
      .map((n) => n * 2)
      .reduce((a, b) => a + b);
  print('  Sum of doubled values: $sum');
}

// Demonstrates error handling in async code
Future<void> errorHandlingDemo() async {
  print('\n=== Error Handling Demo ===');
  
  try {
    await Future.delayed(Duration(milliseconds: 50));
    throw Exception('Simulated error');
  } catch (e) {
    print('Caught error: $e');
  } finally {
    print('Cleanup completed');
  }
}

// Demonstrates Completer
Future<void> completerDemo() async {
  print('\n=== Completer Demo ===');
  
  var completer = Completer<String>();
  
  // Simulate async completion
  Future.delayed(Duration(milliseconds: 100), () {
    completer.complete('Completer finished!');
  });
  
  var result = await completer.future;
  print('Result: $result');
}

void main() async {
  print('=== Async/Await Demo ===');
  
  await sequentialDemo();
  await parallelDemo();
  await streamDemo();
  await errorHandlingDemo();
  await completerDemo();
  
  print('\nAll demos completed!');
}
