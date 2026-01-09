import 'dart:io';
import 'dart:typed_data';

void main() async {
  final file = File('hello.dill');
  final bytes = await file.readAsBytes();
  final len = bytes.length;
  
  print('File length: $len bytes');
  
  // Read from end (Big Endian format)
  int pos = len;
  
  // componentFileSizeInBytes
  pos -= 4;
  int componentFileSizeInBytes = readUint32BE(bytes, pos);
  print('\n=== Component Index (reading from end) ===');
  print('componentFileSizeInBytes: $componentFileSizeInBytes');
  
  // libraryCount
  pos -= 4;
  int libraryCount = readUint32BE(bytes, pos);
  print('libraryCount: $libraryCount');
  
  // libraryOffsets[libraryCount + 1]
  List<int> libraryOffsets = [];
  for (int i = 0; i <= libraryCount; i++) {
    pos -= 4;
    libraryOffsets.insert(0, readUint32BE(bytes, pos));
  }
  print('\nLibrary offsets (${libraryOffsets.length} entries):');
  for (int i = 0; i < libraryOffsets.length; i++) {
    print('  [$i]: ${libraryOffsets[i]}');
  }
  
  // Keep reading remaining index fields
  print('\n=== Values before library offsets (at pos $pos) ===');
  
  // sourceTableCount
  pos -= 4;
  int sourceTableCount = readUint32BE(bytes, pos);
  print('sourceTableCount: $sourceTableCount');
  
  // sourceTableOffsets[sourceTableCount + 1]
  List<int> sourceTableOffsets = [];
  for (int i = 0; i <= sourceTableCount; i++) {
    pos -= 4;
    sourceTableOffsets.insert(0, readUint32BE(bytes, pos));
  }
  print('sourceTableOffsets: first=${sourceTableOffsets.first}, last=${sourceTableOffsets.last}');
  
  // Keep reading
  print('\n=== More values at pos $pos ===');
  for (int i = 0; i < 10; i++) {
    pos -= 4;
    int val = readUint32BE(bytes, pos);
    print('  pos $pos: $val (0x${val.toRadixString(16).padLeft(8, "0")})');
  }
  
  // Now let's understand the exact component index format
  // Reset position and read according to exact format
  print('\n\n=== Exact Component Index Structure ===');
  pos = len - 4;
  
  // Read backwards from very end
  List<(String, int)> indexEntries = [];
  
  // 1. componentFileSizeInBytes
  indexEntries.add(('componentFileSizeInBytes', readUint32BE(bytes, pos)));
  pos -= 4;
  
  // 2. libraryCount  
  indexEntries.add(('libraryCount', readUint32BE(bytes, pos)));
  int libCount = readUint32BE(bytes, pos);
  pos -= 4;
  
  // 3. libraryOffsets[libraryCount+1]
  for (int i = libCount; i >= 0; i--) {
    indexEntries.add(('libraryOffset[$i]', readUint32BE(bytes, pos)));
    pos -= 4;
  }
  
  // 4. sourceTableCount
  indexEntries.add(('sourceTableCount', readUint32BE(bytes, pos)));
  int srcCount = readUint32BE(bytes, pos);
  pos -= 4;
  
  // 5. sourceTableOffsets[sourceTableCount+1]
  for (int i = srcCount; i >= 0; i--) {
    indexEntries.add(('sourceTableOffset[$i]', readUint32BE(bytes, pos)));
    pos -= 4;
  }
  
  // Print what we have so far
  print('Parsed ${indexEntries.length} entries, current pos: $pos');
  
  // Continue reading remaining fields (more offsets)
  print('\nRemaining index values (at pos $pos):');
  for (int i = 0; i < 8; i++) {
    int val = readUint32BE(bytes, pos);
    print('  pos $pos: $val (0x${val.toRadixString(16).padLeft(8, "0")})');
    pos -= 4;
  }
  
  // According to Dart Kernel format these should be:
  // - constantTableSize
  // - canonicalNameTableSize  
  // - metadataMappingsSize
  // - stringTableSize
  
  // Let's look at the start of libraries to find section boundaries
  print('\n=== First library bytes ===');
  int firstLibOffset = libraryOffsets.first;
  print('First library at offset: $firstLibOffset');
  print('Bytes at first library: ${bytes.sublist(firstLibOffset, firstLibOffset + 20)}');
  
  // Last library (user code)
  int lastLibOffset = libraryOffsets[libraryOffsets.length - 2]; // second to last is start of last library
  print('\nLast (user) library at offset: $lastLibOffset');
  print('Bytes at last library: ${bytes.sublist(lastLibOffset, lastLibOffset + 50)}');
  
  // End of libraries
  int endOfLibraries = libraryOffsets.last;
  print('\nEnd of libraries at: $endOfLibraries');
  print('Bytes after libraries: ${bytes.sublist(endOfLibraries, endOfLibraries + 50)}');
  
  // Find canonical names by looking for "main" with length prefix
  print('\n=== Finding canonical names table ===');
  for (int i = lastLibOffset - 1000; i < lastLibOffset && i > 0; i++) {
    if (bytes[i] == 4 && bytes[i+1] == 109 && bytes[i+2] == 97 && bytes[i+3] == 105 && bytes[i+4] == 110) {
      // Found "main" with length 4
      print('Found "main" at offset ${i+1} (length prefix at $i)');
      // Look backwards for table start
      int start = i - 50 > 0 ? i - 50 : 0;
      print('Context before: ${safeString(bytes, start, i + 10)}');
      break;
    }
  }
  
  // Look for string table (contains URIs)
  print('\n=== Finding string table ===');
  String pattern = 'file://';
  for (int i = endOfLibraries; i < len - 10; i++) {
    bool match = true;
    for (int j = 0; j < pattern.length; j++) {
      if (bytes[i + j] != pattern.codeUnits[j]) {
        match = false;
        break;
      }
    }
    if (match) {
      print('Found "file://" at offset $i');
      // Check for length prefix
      print('  Bytes before: ${bytes.sublist(i - 5, i)}');
      break;
    }
  }
}

int readUint32BE(Uint8List bytes, int offset) {
  return (bytes[offset] << 24) | (bytes[offset+1] << 16) | (bytes[offset+2] << 8) | bytes[offset+3];
}

String safeString(Uint8List bytes, int start, int end) {
  return String.fromCharCodes(bytes.sublist(start, end).map((b) => b >= 32 && b < 127 ? b : 46));
}
