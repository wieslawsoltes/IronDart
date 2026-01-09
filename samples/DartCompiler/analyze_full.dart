import 'dart:io';
import 'dart:typed_data';

void main() {
  final file = File('hello.dill');
  final bytes = file.readAsBytesSync();
  final size = bytes.length;
  final data = ByteData.sublistView(Uint8List.fromList(bytes));
  
  print('=== Component Index (from end) ===');
  
  // Read backwards from end
  int pos = size;
  
  // Component file size (last 4 bytes)
  pos -= 4;
  final componentFileSize = data.getUint32(pos, Endian.big);
  print('Component file size: $componentFileSize');
  
  // Library count
  pos -= 4;
  final libraryCount = data.getUint32(pos, Endian.big);
  print('Library count: $libraryCount');
  
  // Library offsets (libraryCount + 1 values)
  pos -= 4 * (libraryCount + 1);
  print('Library offsets start at: $pos');
  final libraryOffsets = <int>[];
  for (int i = 0; i <= libraryCount; i++) {
    libraryOffsets.add(data.getUint32(pos + i * 4, Endian.big));
  }
  print('First library: ${libraryOffsets.first}');
  print('Last library end: ${libraryOffsets.last}');
  
  // More fields before library offsets
  pos -= 4;
  final field1 = data.getUint32(pos, Endian.big);
  print('Field before libs: $field1');
  pos -= 4;
  final field2 = data.getUint32(pos, Endian.big);
  print('Field -2: $field2');
  pos -= 4;
  final field3 = data.getUint32(pos, Endian.big);
  print('Field -3: $field3');
  pos -= 4;
  final field4 = data.getUint32(pos, Endian.big);
  print('Field -4: $field4');
  pos -= 4;
  final field5 = data.getUint32(pos, Endian.big);
  print('Field -5: $field5');
  pos -= 4;
  final field6 = data.getUint32(pos, Endian.big);
  print('Field -6: $field6');
  pos -= 4;
  final field7 = data.getUint32(pos, Endian.big);
  print('Field -7: $field7');
  pos -= 4;
  final field8 = data.getUint32(pos, Endian.big);
  print('Field -8: $field8');
  pos -= 4;
  final field9 = data.getUint32(pos, Endian.big);
  print('Field -9: $field9');
  pos -= 4;
  final field10 = data.getUint32(pos, Endian.big);
  print('Field -10: $field10');
  
  print('\n=== Section analysis ===');
  final libEnd = libraryOffsets.last;
  print('Libraries end at: $libEnd');
  
  // What's in the component index?
  // The component index fields typically are:
  // - String table offset
  // - Canonical names offset  
  // - Metadata mappings offset
  // - etc.
  
  // Let's look at all significant offsets
  final offsets = [field1, field2, field3, field4, field5, field6, field7, field8, field9, field10];
  print('Offsets from index: $offsets');
  
  // Find which offset is the string table
  print('\n=== Examining sections ===');
  for (int i = 0; i < offsets.length; i++) {
    final off = offsets[i];
    if (off > 0 && off < size) {
      print('\nOffset $i = $off:');
      final preview = bytes.sublist(off, off + 20 > size ? size : off + 20);
      print('  Raw: $preview');
      
      // Check if it looks like a string table
      if (off + 4 <= size) {
        final count = data.getUint32(off, Endian.big);
        if (count > 0 && count < 100000) {
          print('  UInt32BE count: $count');
        }
      }
    }
  }
  
  print('\n=== Finding string table ===');
  // The string table in Kernel format is:
  // - UInt32 count of strings
  // - For each string: UInt32 offset into UTF8 data
  // - UTF8 data blob
  
  // Let's examine offset field8 (8159703) which looks like it has small numbers
  final stringTableOffset = field8;
  print('Trying string table at offset $stringTableOffset');
  
  if (stringTableOffset > 0 && stringTableOffset < size) {
    final numStrings = data.getUint32(stringTableOffset, Endian.big);
    print('Number of strings: $numStrings');
    
    if (numStrings > 0 && numStrings < 100000) {
      // Read string offsets
      final stringOffsets = <int>[];
      for (int i = 0; i <= numStrings; i++) {
        if (stringTableOffset + 4 + i * 4 < size) {
          stringOffsets.add(data.getUint32(stringTableOffset + 4 + i * 4, Endian.big));
        }
      }
      print('String offsets count: ${stringOffsets.length}');
      if (stringOffsets.isNotEmpty) {
        print('First few offsets: ${stringOffsets.take(10).toList()}');
      }
      
      // UTF8 data starts after the offsets table
      final utf8Start = stringTableOffset + 4 + (numStrings + 1) * 4;
      print('UTF8 data starts at: $utf8Start');
      
      // Try to read first few strings
      print('First 5 strings:');
      for (int i = 0; i < 5 && i < numStrings; i++) {
        final strStart = utf8Start + stringOffsets[i];
        final strEnd = utf8Start + stringOffsets[i + 1];
        if (strStart < size && strEnd <= size) {
          final strBytes = bytes.sublist(strStart, strEnd);
          try {
            final str = String.fromCharCodes(strBytes);
            print('  [$i]: "$str"');
          } catch (e) {
            print('  [$i]: <binary ${strEnd - strStart} bytes>');
          }
        }
      }
    }
  }
}
