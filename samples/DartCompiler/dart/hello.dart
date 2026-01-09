// hello.dart - Simple Hello World example

void main(List<String> args) {
  print('Hello from Dart!');
  print('This code was compiled and executed by IronDart.');
  
  if (args.isNotEmpty) {
    print('Arguments received: ${args.join(", ")}');
  }
  
  // Demonstrate some basic Dart features
  var numbers = [1, 2, 3, 4, 5];
  var doubled = numbers.map((n) => n * 2).toList();
  print('Numbers: $numbers');
  print('Doubled: $doubled');
  
  var sum = numbers.reduce((a, b) => a + b);
  print('Sum: $sum');
}
