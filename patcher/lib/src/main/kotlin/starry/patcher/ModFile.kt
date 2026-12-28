package starry.patcher

import java.nio.BufferUnderflowException
import java.nio.ByteBuffer
import java.nio.ByteOrder

/**
 * What a mod's DLL says about itself, read without running it.
 *
 * @property id the assembly's name, which stays the same when the file is renamed
 */
class ModFile private constructor(
    val id: String,
    val name: String,
    val version: String,
    val author: String,
    val offByDefault: Boolean,
) {

    companion object {
        private const val INFO = "StarryInfoAttribute"

        fun read(dll: ByteArray): ModFile {
            try {
                val metadata = Metadata(dll)
                if ("MelonLoader" in metadata.references) {
                    throw PatchException("This is a MelonLoader mod for the PC game. It needs a StarryLoader version.")
                }
                val info = metadata.assemblyAttribute(INFO) ?: throw notAMod()
                // The first argument is the mod's class.
                val (_, name, version, author) = info.arguments
                return ModFile(metadata.assemblyName, name, version, author, "OffByDefault" in info.switches)
            } catch (_: BufferUnderflowException) {
                throw notAMod()
            } catch (_: IndexOutOfBoundsException) {
                throw notAMod()
            } catch (_: IllegalArgumentException) {
                throw notAMod()
            }
        }

        private fun notAMod() = PatchException("This is not a StarryLoader mod.")
    }
}

/** @property switches the names of the true/false properties that are set to true */
private class Attribute(val arguments: List<String>, val switches: Set<String>)

/** The parts of .NET metadata (ECMA-335, partition II) that lead to an attribute of the assembly. */
private class Metadata(dll: ByteArray) {

    private val data = ByteBuffer.wrap(dll).order(ByteOrder.LITTLE_ENDIAN)
    private val heapSizes: Int
    private val rowCounts = IntArray(64)
    private val tableStarts = IntArray(64)
    private var strings = 0
    private var blobs = 0

    init {
        val root = findRoot()
        require(data.getInt(root) == 0x424A5342)
        var header = root + 16 + data.getInt(root + 12)
        val streams = u16(header + 2)
        header += 4
        var tables = 0
        repeat(streams) {
            val start = root + data.getInt(header)
            val name = text(header + 8)
            when (name) {
                "#~" -> tables = start
                "#Strings" -> strings = start
                "#Blob" -> blobs = start
            }
            // Names are padded to four bytes, including the zero at the end.
            header += 8 + (name.length + 4) / 4 * 4
        }
        heapSizes = data.get(tables + 6).toInt()
        val present = data.getLong(tables + 8)
        var position = tables + 24
        for (table in 0 until 64) {
            if (present ushr table and 1L == 0L) continue
            rowCounts[table] = data.getInt(position)
            position += 4
        }
        for (table in COLUMNS.indices) {
            tableStarts[table] = position
            position += rowCounts[table] * COLUMNS[table].sumOf(::size)
        }
    }

    val assemblyName: String get() = string(cell(ASSEMBLY, 1, 7))

    val references: List<String> get() = (1..rowCounts[ASSEMBLY_REF]).map { string(cell(ASSEMBLY_REF, it, 6)) }

    /** The first attribute with this class name, or null if the assembly has none. Its arguments have to be text. */
    fun assemblyAttribute(className: String): Attribute? {
        for (row in 1..rowCounts[CUSTOM_ATTRIBUTE]) {
            val constructor = cell(CUSTOM_ATTRIBUTE, row, 1)
            if (constructor and 7 != MEMBER_REF_CONSTRUCTOR) continue
            val parent = cell(MEMBER_REF, constructor ushr 3, 0)
            if (parent and 7 != TYPE_REF_PARENT || string(cell(TYPE_REF, parent ushr 3, 1)) != className) continue
            data.position(blobs + cell(CUSTOM_ATTRIBUTE, row, 2))
            compressed()
            require(data.short.toInt() == 1)
            return Attribute(List(4) { blobText() }, switches())
        }
        return null
    }

    private fun switches(): Set<String> = buildSet {
        repeat(data.short.toInt()) {
            // Anything else is from a newer StarryLoader, and its length isn't known.
            if (data.get().toInt() != PROPERTY || data.get().toInt() != BOOLEAN) return@buildSet
            val name = blobText()
            if (data.get().toInt() == 1) add(name)
        }
    }

    private fun blobText(): String {
        val length = compressed()
        // A damaged file can claim more than the phone has memory for.
        require(length <= data.remaining())
        val bytes = ByteArray(length)
        data.get(bytes)
        return String(bytes)
    }

    private fun findRoot(): Int {
        val pe = data.getInt(0x3C)
        val sections = u16(pe + 6)
        val optional = pe + 24
        val directories = optional + if (u16(optional) == 0x20B) 112 else 96
        val sectionTable = optional + u16(pe + 20)
        fun offset(address: Int): Int {
            for (i in 0 until sections) {
                val section = sectionTable + 40 * i
                val start = data.getInt(section + 12)
                if (address in start until start + data.getInt(section + 16)) return address - start + data.getInt(section + 20)
            }
            throw IllegalArgumentException("No section holds $address")
        }
        val clrHeader = offset(data.getInt(directories + 14 * 8))
        return offset(data.getInt(clrHeader + 8))
    }

    private fun cell(table: Int, row: Int, column: Int): Int {
        require(row in 1..rowCounts[table])
        val columns = COLUMNS[table]
        val position = tableStarts[table] + (row - 1) * columns.sumOf(::size) + columns.take(column).sumOf(::size)
        return if (size(columns[column]) == 2) u16(position) else data.getInt(position)
    }

    private fun size(column: Column): Int = when (column) {
        is Fixed -> column.bytes
        is Heap -> if (heapSizes and column.flag == 0) 2 else 4
        is Index -> if (column.tables.maxOf { rowCounts[it] } < 1 shl (16 - column.tagBits)) 2 else 4
    }

    private fun u16(position: Int) = data.getShort(position).toInt() and 0xFFFF

    private fun string(offset: Int) = text(strings + offset)

    private fun text(position: Int): String {
        var end = position
        while (data.get(end) != 0.toByte()) end++
        return String(data.array(), position, end - position)
    }

    private fun compressed(): Int {
        val first = data.get().toInt() and 0xFF
        fun next() = data.get().toInt() and 0xFF
        return when {
            first and 0x80 == 0 -> first
            first and 0x40 == 0 -> (first and 0x3F shl 8) or next()
            else -> (first and 0x1F shl 24) or (next() shl 16) or (next() shl 8) or next()
        }
    }

    private sealed interface Column
    private class Fixed(val bytes: Int) : Column
    private class Heap(val flag: Int) : Column
    private class Index(val tagBits: Int, vararg val tables: Int) : Column

    private companion object {
        const val TYPE_REF = 0x01
        const val MEMBER_REF = 0x0A
        const val CUSTOM_ATTRIBUTE = 0x0C
        const val ASSEMBLY = 0x20
        const val ASSEMBLY_REF = 0x23
        const val MEMBER_REF_CONSTRUCTOR = 3
        const val TYPE_REF_PARENT = 1
        const val PROPERTY = 0x54
        const val BOOLEAN = 0x02

        val TWO = Fixed(2)
        val FOUR = Fixed(4)
        val STRING = Heap(1)
        val GUID = Heap(2)
        val BLOB = Heap(4)
        val TYPE = Index(2, 0x02, 0x01, 0x1B)
        val METHOD = Index(1, 0x06, 0x0A)

        fun to(table: Int) = Index(0, table)

        /** The columns of every table up to AssemblyRef. All of them are needed to find where a table starts. */
        val COLUMNS: List<List<Column>> = listOf(
            listOf(TWO, STRING, GUID, GUID, GUID),
            listOf(Index(2, 0x00, 0x1A, 0x23, 0x01), STRING, STRING),
            listOf(FOUR, STRING, STRING, TYPE, to(0x04), to(0x06)),
            listOf(to(0x04)),
            listOf(TWO, STRING, BLOB),
            listOf(to(0x06)),
            listOf(FOUR, TWO, TWO, STRING, BLOB, to(0x08)),
            listOf(to(0x08)),
            listOf(TWO, TWO, STRING),
            listOf(to(0x02), TYPE),
            listOf(Index(3, 0x02, 0x01, 0x1A, 0x06, 0x1B), STRING, BLOB),
            listOf(TWO, Index(2, 0x04, 0x08, 0x17), BLOB),
            listOf(
                Index(
                    5, 0x06, 0x04, 0x01, 0x02, 0x08, 0x09, 0x0A, 0x00, 0x0E, 0x17, 0x14, 0x11, 0x1A, 0x1B, 0x20, 0x23,
                    0x26, 0x27, 0x28, 0x2A, 0x2C, 0x2B,
                ),
                Index(3, 0x06, 0x0A),
                BLOB,
            ),
            listOf(Index(1, 0x04, 0x08), BLOB),
            listOf(TWO, Index(2, 0x02, 0x06, 0x20), BLOB),
            listOf(TWO, FOUR, to(0x02)),
            listOf(FOUR, to(0x04)),
            listOf(BLOB),
            listOf(to(0x02), to(0x14)),
            listOf(to(0x14)),
            listOf(TWO, STRING, TYPE),
            listOf(to(0x02), to(0x17)),
            listOf(to(0x17)),
            listOf(TWO, STRING, BLOB),
            listOf(TWO, to(0x06), Index(1, 0x14, 0x17)),
            listOf(to(0x02), METHOD, METHOD),
            listOf(STRING),
            listOf(BLOB),
            listOf(TWO, Index(1, 0x04, 0x06), STRING, to(0x1A)),
            listOf(FOUR, to(0x04)),
            listOf(FOUR, FOUR),
            listOf(FOUR),
            listOf(FOUR, TWO, TWO, TWO, TWO, FOUR, BLOB, STRING, STRING),
            listOf(FOUR),
            listOf(FOUR, FOUR, FOUR),
            listOf(TWO, TWO, TWO, TWO, FOUR, BLOB, STRING, STRING, BLOB),
        )
    }
}
